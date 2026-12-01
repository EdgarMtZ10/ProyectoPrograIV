using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web;

namespace WsConsultasUsuarios
{
    public class Repositorio
    {
        private static readonly object Candado = new object();
        private static IMongoCollection<BsonDocument> _coleccion;

        private static string Config(string llave)
        {
            string valor = ConfigurationManager.AppSettings[llave];

            if (string.IsNullOrWhiteSpace(valor))
            {
                throw new ConfigurationErrorsException(
                    "Falta la llave '" + llave + "' en Web.config");
            }

            return valor;
        }

        private static IMongoCollection<BsonDocument> Coleccion()
        {
            if (_coleccion == null)
            {
                lock (Candado)
                {
                    if (_coleccion == null)
                    {
                        string host = Config("MongoHost");
                        int puerto = int.Parse(Config("MongoPort"));
                        string baseDatos = Config("MongoBase");
                        string nombreColeccion = Config("MongoColeccion");

                        var configuracion = new MongoClientSettings
                        {
                            Server = new MongoServerAddress(host, puerto),
                            ServerSelectionTimeout = TimeSpan.FromSeconds(5)
                        };

                        var cliente = new MongoClient(configuracion);

                        _coleccion = cliente
                            .GetDatabase(baseDatos)
                            .GetCollection<BsonDocument>(nombreColeccion);
                    }
                }
            }

            return _coleccion;
        }

        private static string Texto(BsonDocument documento, string campo)
        {
            if (!documento.Contains(campo) ||
                documento[campo].IsBsonNull)
            {
                return "";
            }

            return documento[campo].ToString();
        }

        private static UsuarioDto ConvertirUsuario(BsonDocument documento)
        {
            if (documento == null)
            {
                return null;
            }

            return new UsuarioDto
            {
                Identificacion = Texto(documento, "identificacion"),
                Nombre = Texto(documento, "nombre"),
                PrimerApellido = Texto(documento, "primerApellido"),
                SegundoApellido = Texto(documento, "segundoApellido"),
                Correo = Texto(documento, "correo"),
                Usuario = Texto(documento, "usuario"),
                Estado = Texto(documento, "estado"),
                Tipo = Texto(documento, "tipo")
            };
        }

        public UsuarioDto[] ListarUsuarios(string filtro)
        {
            var documentos = Coleccion()
                .Find(FilterDefinition<BsonDocument>.Empty)
                .ToList();

            var usuarios = documentos
                .Select(ConvertirUsuario);

            if (!string.IsNullOrWhiteSpace(filtro))
            {
                string texto = filtro.Trim();

                usuarios = usuarios.Where(u =>
                    Contiene(u.Identificacion, texto) ||
                    Contiene(u.Nombre, texto) ||
                    Contiene(u.PrimerApellido, texto) ||
                    Contiene(u.SegundoApellido, texto) ||
                    Contiene(u.Correo, texto) ||
                    Contiene(u.Usuario, texto) ||
                    Contiene(u.Estado, texto) ||
                    Contiene(u.Tipo, texto));
            }

            return usuarios.ToArray();
        }

        private static bool Contiene(string valor, string filtro)
        {
            return !string.IsNullOrEmpty(valor) &&
                valor.IndexOf(
                    filtro,
                    StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public UsuarioDto ObtenerUsuario(string identificacion)
        {
            if (string.IsNullOrWhiteSpace(identificacion))
            {
                return null;
            }

            var condicion = Builders<BsonDocument>.Filter.Eq(
                "identificacion",
                identificacion.Trim());

            var documento = Coleccion()
                .Find(condicion)
                .FirstOrDefault();

            return ConvertirUsuario(documento);
        }
    }
}