# Base de datos PostgreSQL

La aplicación tiene dos modos de guardar datos y elige solo según si existe una **cadena de conexión**:

| Modo | Cuándo | Qué pasa |
|---|---|---|
| **PostgreSQL** | Hay `ConnectionStrings:ServiciosEstudiantiles` | Los datos se guardan de verdad y no se pierden al reiniciar |
| En memoria | No hay cadena y estás en desarrollo | Datos de prueba que se borran al reiniciar |

Al arrancar, la API escribe en la ventana de Salida: `Almacenamiento de datos: PostgreSQL` o `EN MEMORIA`. Fuera de desarrollo, sin cadena de conexión la API **no arranca** (para no perder datos por accidente).

## Scripts (carpeta `db/`)

Se ejecutan **en este orden**, conectada a la base `servicios_estudiantiles`:

| Archivo | Qué hace |
|---|---|
| `00-crear-rol.sql` | Crea el usuario `app_servicios` con el que se conecta la API (**cambia la contraseña antes**) |
| `01-esquema.sql` | Crea las 17 tablas, llaves foráneas, índices, validaciones y el candado de cupo |
| `02-datos-iniciales.sql` | Las 23 actividades del cartel, los 5 tipos de documento y 4 cuentas de prueba |
| `03-permisos.sql` | Le da a `app_servicios` solo lo necesario (leer, insertar, actualizar) |

## Instalación en Windows (sin Docker)

1. Descarga el instalador de **PostgreSQL 18** de https://www.postgresql.org/download/windows/ y ejecútalo.
   - Deja marcados **PostgreSQL Server**, **pgAdmin 4** y **Command Line Tools**.
   - Te pide una contraseña para el superusuario `postgres`: **guárdala** (solo la usas para administrar, no va en la aplicación).
   - Puerto: `5432` (el predeterminado).
2. Abre **pgAdmin 4**, conéctate al servidor con la contraseña de `postgres`.
3. Clic derecho en **Databases → Create → Database…**, nombre `servicios_estudiantiles`, **Save**.
4. Abre el archivo `db/00-crear-rol.sql` en un editor y cambia `CAMBIA_ESTA_CONTRASENA` por una contraseña propia (letras y números, sin `;` ni espacios). Guárdala también para el paso 6.
5. En pgAdmin: clic derecho sobre la base `servicios_estudiantiles` → **Query Tool**. Usa el ícono de carpeta (**Open File**) y ejecuta con **F5**, en orden, `00`, `01`, `02` y `03`. Cada uno debe terminar con *Query returned successfully*.
6. Para confirmar: en el árbol, **servicios_estudiantiles → Schemas → public → Tables** debe mostrar 17 tablas. Clic derecho en `actividad` → **View/Edit Data → All Rows** debe mostrar 23 actividades.

## Conectar la API

1. Paquetes de Entity Framework (una sola vez, en la raíz del repo). Se fija la versión 10 porque la más nueva pide un .NET más reciente:
   ```
   dotnet add src/Infraestructura package Microsoft.EntityFrameworkCore --version 10.0.13
   dotnet add src/Infraestructura package Npgsql.EntityFrameworkCore.PostgreSQL --version 10.0.0
   ```
   Si marca que una versión no existe, usa `--version "10.*"` en ese comando.
2. Guarda la cadena de conexión como **secreto** (no en el código ni en Git). Pon la contraseña del paso 4:
   ```
   dotnet user-secrets init --project src/Api
   dotnet user-secrets set "ConnectionStrings:ServiciosEstudiantiles" "Host=localhost;Port=5432;Database=servicios_estudiantiles;Username=app_servicios;Password=TU_CONTRASENA" --project src/Api
   ```
3. `dotnet build` y ejecuta la API. En Salida debe decir `Almacenamiento de datos: PostgreSQL`.

## Cómo comprobar que funciona

1. Crea una contraseña desde la web con `admin@ipn.mx` (el código llega a Mailpit).
2. En pgAdmin: `usuario → View/Edit Data`. La fila de admin ahora tiene `hash_contrasena` (un texto que empieza con `pbkdf2-sha256$`).
3. **Reinicia la API**: ya no hay que crear de nuevo la contraseña. Eso confirma que los datos persisten.

## Datos del cartel que debes revisar

- **Cupo:** el cartel no lo dice. Se cargó **30** en todas; el administrador lo ajusta en la pantalla *Actividades*.
- **Horarios y nombres:** se transcribieron de las imágenes del cartel. Algunos estaban cortados entre imágenes (por ejemplo Voleibol, Atletismo, Karate Do y Básquetbol Nuevos Valores). **Verifícalos** contra el cartel original y corrígelos en `db/02-datos-iniciales.sql` antes de ejecutarlo, o después con el `UPDATE` correspondiente.
- **Coaches:** cada actividad muestra el instructor del cartel. Para que un coach vea a sus alumnos y revise documentos, el administrador da de alta su cuenta (*Usuarios y roles*) y la liga a su actividad (*Actividades*). Los coaches solo manejan actividades **deportivas**.
- **Documentos requeridos** (de los requisitos del cartel): credencial vigente del IPN, horario de clases (SAES), vigencia de derechos IMSS y certificado médico vigente. El original se presenta además en persona para cotejo.
- Las 4 cuentas de prueba (`admin@`, `coach@`, `medico@`, `directivo@ipn.mx`) son solo para desarrollo. En producción se borran y el administrador real se da de alta aparte.

## Seguridad de la base de datos

- La API usa un usuario **sin permisos de administrador**: no puede crear ni borrar tablas, ni borrar filas.
- La **bitácora** (`registro_acceso`) solo admite insertar y consultar: la aplicación no puede modificarla.
- **Candado de cupo:** un disparador (`trg_inscripcion_cupo`) cuenta las inscripciones dentro de la base de datos, así que aunque dos alumnos se inscriban al mismo tiempo nunca se pasa del cupo.
- Hay validaciones en la propia base: correos solo `@ipn.mx`, roles y estados válidos, un alumno no repite inscripción, una sola lista por alumno y fecha.
- Los archivos subidos **no** se guardan en la base: van cifrados en disco (`ArchivosSubidos`) y la base guarda solo su nombre.
- Los datos de salud (`expediente_clinico`, `consulta`) son sensibles. En el servidor final, cifra el disco y limita quién puede conectarse al puerto 5432 (solo la API).

## Respaldos

Respaldo completo (pide la contraseña de `postgres`):
```
pg_dump -U postgres -d servicios_estudiantiles -F c -f respaldo.dump
```
Restaurar en una base vacía:
```
pg_restore -U postgres -d servicios_estudiantiles respaldo.dump
```
Guarda los respaldos junto con la carpeta `ArchivosSubidos`: sin ella, los documentos no se pueden abrir.

## Empezar de cero

En pgAdmin: clic derecho sobre `servicios_estudiantiles` → **Delete**, vuelve a crearla y ejecuta `01`, `02` y `03` (el rol `00` ya existe).

## Con Docker (cuando funcione Docker Desktop)

`docker compose up --build` crea la base y ejecuta los 4 scripts solo la primera vez. La contraseña de `app_servicios` en `db/00-crear-rol.sql` debe ser la misma que `DB_PASSWORD` en el archivo `.env`.

## Errores comunes

| Mensaje | Causa |
|---|---|
| `password authentication failed for user "app_servicios"` | La contraseña de la cadena de conexión no es la del script `00` |
| `permission denied for table ...` | Falta ejecutar `03-permisos.sql` |
| `relation "usuario" does not exist` | Falta `01-esquema.sql`, o se ejecutó en otra base (por ejemplo `postgres`) |
| `role "app_servicios" already exists` | El `00` ya se ejecutó: salta al `01` |
| La API dice `EN MEMORIA` | No se guardó el secreto: repite `dotnet user-secrets set ...` (mismo `--project src/Api`) |
| `Failed to connect to 127.0.0.1:5432` | El servicio de PostgreSQL no está corriendo (Servicios de Windows → *postgresql-x64-18* → Iniciar) |
