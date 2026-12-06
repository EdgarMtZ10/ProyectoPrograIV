using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.Services.Protocols;
using MySql.Data.MySqlClient;

namespace WsConsultasVerificador
{
    // Repositorio de consultas(solo lectura) contra MySQL (SistemaVerificador)
    public class Repositorio
    {
        private readonly string cadenaConexion;
        private readonly int pedidosPorPagina;

        public Repositorio()
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings["SistemaVerificadorConn"];
            cadenaConexion = setting != null ? setting.ConnectionString : string.Empty;

            int cantidad;
            pedidosPorPagina = int.TryParse(ConfigurationManager.AppSettings["PedidosPorPagina"], out cantidad) && cantidad > 0
                ? cantidad
                : 10;
        }

        // CLIENTE1: datos del cliente en MySQL, null si todavía no está registrado
        public ClienteDto ObtenerCliente(string identificacion)
        {
            ValidarIdentificacion(identificacion);

            const string sql = @"
                SELECT ID_CLIENTE, SIG_PAIS, NOMBRE, PRIM_APELLIDO, SEG_APELLIDO,
                       CORREO, TELEFONO, DIRECCION
                FROM CLIENTE
                WHERE ID_CLIENTE = @id;";

            try
            {
                using (MySqlConnection conn = new MySqlConnection(cadenaConexion))
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@id", MySqlDbType.VarChar, 20).Value = identificacion.Trim();

                    conn.Open();
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return null;

                        return new ClienteDto
                        {
                            Identificacion = reader.GetString(0),
                            SiglasPais = reader.GetString(1),
                            Nombre = reader.GetString(2),
                            PrimerApellido = reader.GetString(3),
                            SegundoApellido = reader.GetString(4),
                            Correo = reader.GetString(5),
                            Telefono = reader.GetString(6),
                            Direccion = reader.GetString(7)
                        };
                    }
                }
            }
            catch (SoapException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new SoapException("No se pudo consultar el cliente.", SoapException.ServerFaultCode);
            }
        }

        // CLIENTE1: el número de compra más alto + 1 
        public string SiguienteNumeroCompra()
        {
            const string sql = @"
                SELECT COALESCE(MAX(CAST(ID_COMPRA AS UNSIGNED)), 0) + 1
                FROM COMPRA;";

            try
            {
                using (MySqlConnection conn = new MySqlConnection(cadenaConexion))
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    conn.Open();
                    long siguiente = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    return siguiente.ToString(CultureInfo.InvariantCulture);
                }
            }
            catch (Exception)
            {
                throw new SoapException("No se pudo obtener el número de compra.", SoapException.ServerFaultCode);
            }
        }

        // CLIENTE4: compras del cliente, de la más reciente a la más antigua, paginadas.
        // El filtro busca en número, fecha (yyyyMMdd, yyyyMM o dd/MM/yyyy) y total (0.00).
        public PaginaPedidosDto ListarPedidos(string idCliente, string filtro, string pagina)
        {
            ValidarIdentificacion(idCliente);
            ValidarFiltro(filtro);
            int numeroPagina = LeerPagina(pagina);
            string patron = PrepararPatronLike(filtro);

            const string condicion = @"
                WHERE ID_CLIENTE = @id
                  AND (@patron IS NULL
                       OR ID_COMPRA LIKE @patron
                       OR DATE_FORMAT(FECHA_COMPRA, '%Y%m%d') LIKE @patron
                       OR DATE_FORMAT(FECHA_COMPRA, '%d/%m/%Y') LIKE @patron
                       OR CAST(TOTAL_COMPRA AS CHAR) LIKE @patron)";

            string sqlContar = "SELECT COUNT(*) FROM COMPRA " + condicion + ";";

            string sqlPagina = @"
                SELECT ID_COMPRA,
                       DATE_FORMAT(FECHA_COMPRA, '%Y%m%d') AS FECHA,
                       TOTAL_COMPRA
                FROM COMPRA " + condicion + @"
                ORDER BY FECHA_COMPRA DESC, CAST(ID_COMPRA AS UNSIGNED) DESC
                LIMIT @inicio, @cantidad;";

            try
            {
                using (MySqlConnection conn = new MySqlConnection(cadenaConexion))
                {
                    conn.Open();

                    int totalRegistros;
                    using (MySqlCommand cmd = new MySqlCommand(sqlContar, conn))
                    {
                        AgregarParametrosFiltro(cmd, idCliente, patron);
                        totalRegistros = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    int totalPaginas = (totalRegistros + pedidosPorPagina - 1) / pedidosPorPagina;
                    if (totalPaginas > 0 && numeroPagina > totalPaginas)
                        numeroPagina = totalPaginas;

                    var pedidos = new List<PedidoDto>();
                    if (totalRegistros > 0)
                    {
                        using (MySqlCommand cmd = new MySqlCommand(sqlPagina, conn))
                        {
                            AgregarParametrosFiltro(cmd, idCliente, patron);
                            cmd.Parameters.Add("@inicio", MySqlDbType.Int32).Value = (numeroPagina - 1) * pedidosPorPagina;
                            cmd.Parameters.Add("@cantidad", MySqlDbType.Int32).Value = pedidosPorPagina;

                            using (MySqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    pedidos.Add(new PedidoDto
                                    {
                                        NumeroCompra = reader.GetString(0),
                                        FechaCompra = reader.GetString(1),
                                        TotalCompra = reader.GetDecimal(2).ToString("0.00", CultureInfo.InvariantCulture)
                                    });
                                }
                            }
                        }
                    }

                    return new PaginaPedidosDto
                    {
                        Pedidos = pedidos.ToArray(),
                        Pagina = numeroPagina.ToString(CultureInfo.InvariantCulture),
                        TotalPaginas = totalPaginas.ToString(CultureInfo.InvariantCulture),
                        TotalRegistros = totalRegistros.ToString(CultureInfo.InvariantCulture)
                    };
                }
            }
            catch (SoapException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new SoapException("No se pudo consultar los pedidos.", SoapException.ServerFaultCode);
            }
        }

        // CLIENTE4 detalle: solo devuelve la compra si pertenece a ese cliente; null si no
        public PedidoDetalleDto ObtenerPedido(string idCliente, string numeroCompra)
        {
            ValidarIdentificacion(idCliente);
            ValidarNumeroCompra(numeroCompra);

            const string sqlEncabezado = @"
                SELECT ID_COMPRA,
                       DATE_FORMAT(FECHA_COMPRA, '%Y%m%d') AS FECHA,
                       TOTAL_COMPRA
                FROM COMPRA
                WHERE ID_COMPRA = @numero AND ID_CLIENTE = @id;";

            const string sqlLineas = @"
                SELECT ID_PRODUCTO, CANTIDAD
                FROM DETALLE_COMPRA
                WHERE ID_COMPRA = @numero
                ORDER BY ID_DETALLE ASC;";

            try
            {
                using (MySqlConnection conn = new MySqlConnection(cadenaConexion))
                {
                    conn.Open();

                    PedidoDetalleDto pedido;
                    using (MySqlCommand cmd = new MySqlCommand(sqlEncabezado, conn))
                    {
                        cmd.Parameters.Add("@numero", MySqlDbType.VarChar, 10).Value = numeroCompra.Trim();
                        cmd.Parameters.Add("@id", MySqlDbType.VarChar, 20).Value = idCliente.Trim();

                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                                return null;

                            pedido = new PedidoDetalleDto
                            {
                                NumeroCompra = reader.GetString(0),
                                FechaCompra = reader.GetString(1),
                                TotalCompra = reader.GetDecimal(2).ToString("0.00", CultureInfo.InvariantCulture),
                                Lineas = new LineaPedidoDto[0]
                            };
                        }
                    }

                    var lineas = new List<LineaPedidoDto>();
                    using (MySqlCommand cmd = new MySqlCommand(sqlLineas, conn))
                    {
                        cmd.Parameters.Add("@numero", MySqlDbType.VarChar, 10).Value = numeroCompra.Trim();

                        using (MySqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                lineas.Add(new LineaPedidoDto
                                {
                                    Codigo = reader.GetString(0),
                                    Cantidad = reader.GetInt32(1).ToString(CultureInfo.InvariantCulture)
                                });
                            }
                        }
                    }

                    pedido.Lineas = lineas.ToArray();
                    return pedido;
                }
            }
            catch (SoapException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new SoapException("No se pudo consultar el detalle del pedido.", SoapException.ServerFaultCode);
            }
        }

        // ---------- Auxiliares ----------

        private static void AgregarParametrosFiltro(MySqlCommand cmd, string idCliente, string patron)
        {
            cmd.Parameters.Add("@id", MySqlDbType.VarChar, 20).Value = idCliente.Trim();
            cmd.Parameters.Add("@patron", MySqlDbType.VarChar, 205).Value = (object)patron ?? DBNull.Value;
        }

        // Vacío -> null (sin filtro). 
        private static string PrepararPatronLike(string filtro)
        {
            if (string.IsNullOrWhiteSpace(filtro))
                return null;

            string escapado = filtro.Trim()
                .Replace(@"\", @"\\")
                .Replace("%", @"\%")
                .Replace("_", @"\_");
            return "%" + escapado + "%";
        }

        // Página vacía o inválida -> 1
        private static int LeerPagina(string pagina)
        {
            int numero;
            if (int.TryParse((pagina ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out numero) && numero > 0)
                return numero;
            return 1;
        }

        // obligatoria, letras o dígitos, máximo 20 
        private static void ValidarIdentificacion(string identificacion)
        {
            string valor = (identificacion ?? string.Empty).Trim();
            if (!Regex.IsMatch(valor, @"^[A-Za-z0-9]{1,20}$"))
                throw new SoapException("identificacion: es obligatoria, solo letras o dígitos y máximo 20 caracteres.", SoapException.ClientFaultCode);
        }

        // solo dígitos, máximo 10 
        private static void ValidarNumeroCompra(string numeroCompra)
        {
            string valor = (numeroCompra ?? string.Empty).Trim();
            if (!Regex.IsMatch(valor, @"^\d{1,10}$"))
                throw new SoapException("numero de compra: es obligatorio, solo dígitos y máximo 10 caracteres.", SoapException.ClientFaultCode);
        }

        private static void ValidarFiltro(string filtro)
        {
            if (filtro != null && filtro.Length > 100)
                throw new SoapException("filtro: máximo 100 caracteres.", SoapException.ClientFaultCode);
        }
    }
}