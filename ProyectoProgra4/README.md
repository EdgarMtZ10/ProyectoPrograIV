# Nova Online - Sistema de Ventas y Distribución

Proyecto final de Programación IV (CUC, III Cuatrimestre 2026).
Integrantes: Jean Carlo Navarro, Edgar Martínez y Josué.

## ¿Qué contiene?

| Carpeta | Componente | Tecnología | Puerto |
|---|---|---|---|
| `almacen` | Almacén (productos, proveedores, compras, salidas) | Java + SQL Server | 5000 |
| `verificador` | Verificador (clientes y compras de clientes) | Python + MySQL | 5001 |
| `ws/WsAlmacen` | Servicio web del almacén | C# ASMX | 5100 |
| `ws/WsVerificador` | Servicio web del verificador | C# ASMX | 5200 |
| `ws/WsAutenticacion` | Login y registro de usuarios | C# ASMX + MongoDB | 5300 |
| `ws/WsConsultasAlmacen` | Consultas del almacén | C# ASMX + SQL Server | 5400 |
| `ws/WsConsultasVerificador` | Consultas de clientes y pedidos | C# ASMX + MySQL | 5500 |
| `ws/WsConsultasUsuarios` | Consultas de usuarios | C# ASMX + MongoDB | 5600 |
| `web/WebAdmin` | Sitio administrativo | ASP.NET MVC 5 | 5700 |
| `web/WebCliente` | Tienda en línea para clientes | ASP.NET MVC 5 | 5800 |
| `simulador` | Simulador de pruebas por sockets (avance 1) | C# WinForms | — |

Todos los proyectos C# usan .NET Framework 4.7.2. Los datos sensibles viajan cifrados con AES.

## 1. Bases de datos (solo la primera vez)

- **SQL Server:** ejecutar `almacen/bd/almacen.sql` en SSMS (crea `NovaOnlineAlmacen`). El usuario `sa` debe estar activo y el TCP/IP en el puerto 1433.
- **MySQL:** ejecutar `DataBase/SCRIPT_MYSQL_SISTEMAVERIFICADOR.sql` en Workbench (crea `SistemaVerificador`). Poner la contraseña de MySQL en `verificador/config.py`.
- **MongoDB:** con el servicio encendido (puerto 27017), ejecutar `ws/WsAutenticacion/bd/autenticacion.js` en mongosh. Crea la base `NovaOnline` con un usuario administrador y un cliente de prueba.

## 2. Encender los servidores (en este orden)

**Almacén** (terminal en `ProyectoProgra4`):

```powershell
Get-ChildItem -Recurse almacen -Filter *.java | Resolve-Path -Relative | Out-File -Encoding ascii fuentes.txt
javac -encoding UTF-8 -d bin -cp "lib\mssql-jdbc-13.6.0.jre11.jar" '@fuentes.txt'
java -cp "bin;lib\mssql-jdbc-13.6.0.jre11.jar" almacen.socket.Main 5000 localhost 1433 NovaOnlineAlmacen sa CLAVE_SA
```

**Verificador** (otra terminal):

```powershell
pip install mysql-connector-python
cd verificador
py servidor.py
```

## 3. Servicios web y sitios

Abrir cada solución (`.sln` o `.slnx`) en Visual Studio y ejecutarla. Los servicios van antes que los sitios:

1. `WsAlmacen`, `WsVerificador`, `WsAutenticacion`
2. `WsConsultasAlmacen`, `WsConsultasVerificador`, `WsConsultasUsuarios`
3. `WebAdmin` (http://localhost:5700) y `WebCliente` (http://localhost:5800)

**Correo:** para que se envíen la factura y la contraseña de los usuarios nuevos:
- WebCliente: crear `web/WebCliente/Secretos.config` con `SmtpUsuario` y `SmtpContrasena` (no se sube al repositorio).
- WebAdmin: crear las variables de entorno de usuario `NOVA_SMTP_USUARIO` y `NOVA_SMTP_CLAVE` y reiniciar Visual Studio.

## 4. Bitácoras

Cada componente guarda una línea JSON por movimiento (fecha, entrada, salida y resultado):

- Verificador: `verificador/bitacora.txt`
- Almacén: `bitacora_almacen.txt` (en la carpeta desde donde se ejecuta)
- WsVerificador y WsAutenticacion: carpeta `App_Data` de cada servicio

## Problemas comunes

- **Visual Studio no compila porque Windows bloqueó las DLL descargadas:** borrar la carpeta `bin` del proyecto y recompilar.
- **El almacén no se conecta a SQL Server:** revisar que el TCP/IP esté habilitado en el puerto 1433 y la clave de `sa`.
- **"No se pudo conectar con el almacén":** el almacén (puerto 5000) debe estar encendido antes que el verificador.
- **Para apagar** el almacén o el verificador: `Ctrl + C` en su terminal.
