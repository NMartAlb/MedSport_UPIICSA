
-- Datos iniciales. Generado a partir del cartel «Actividades Deportivas 2027-1» de UPIICSA.
-- Los usuarios de abajo son SOLO para pruebas: en producción se borran y el administrador real se da de alta aparte.
-- Los ids se asignan en orden (1, 2, 3...), por eso coach@ipn.mx es el usuario 2.

INSERT INTO usuario (correo, nombre_completo, rol) VALUES
    ('admin@ipn.mx', 'Administrador del sistema', 'Administrador'),
    ('coach@ipn.mx', 'Coach de prueba', 'Coach'),
    ('medico@ipn.mx', 'Personal médico de prueba', 'PersonalMedico'),
    ('directivo@ipn.mx', 'Directivo de prueba', 'Directivo');

INSERT INTO tipo_documento (nombre, descripcion, contexto) VALUES
    ('Credencial vigente del IPN', 'Foto o escaneo legible por ambos lados.', 'Actividad'),
    ('Horario de clases (SAES)', 'Comprobante de horario vigente descargado del SAES.', 'Actividad'),
    ('Vigencia de derechos IMSS', 'Constancia de vigencia de derechos vigente.', 'Actividad'),
    ('Certificado médico vigente', 'Certificado médico vigente. El original se presenta para cotejo en el Gimnasio UPIICSA.', 'Actividad'),
    ('Certificado médico', 'Certificado médico para el nuevo ingreso al servicio médico.', 'NuevoIngresoMedico'),
    ('Constancia de vigencia de derechos IMSS', 'Constancia vigente de vigencia de derechos del IMSS para el expediente de afiliación médica.', 'AfiliacionMedica');
-- cupo_maximo = 30 es provisional: el cartel no lo indica.
-- El administrador lo ajusta por actividad.
-- El coach de prueba se asigna a dos actividades para facilitar las pruebas.

INSERT INTO actividad (
    nombre,
    deporte_id,
    horario,
    instructor_nombre,
    coach_id,
    cupo_maximo,
    tipos_documento_requeridos
)
SELECT
    datos.nombre,
    d.id,
    datos.horario,
    datos.instructor_nombre,
    datos.coach_id,
    datos.cupo_maximo,
    datos.tipos_documento_requeridos
FROM (
    VALUES
    ('Básquetbol Nuevos Valores', 'Básquetbol', 'Lunes a viernes (horario por confirmar)', 'Rodolfo Gutiérrez Martínez', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Básquetbol Selecciones', 'Básquetbol', 'Lunes a viernes 09:00-12:00 · martes y jueves 14:00-16:00', 'Marcos Bautista López', 2, 30, ARRAY[1,2,3,4]::integer[]),
    ('Voleibol', 'Voleibol', 'Selectivo femenil: lunes y miércoles 16:30-18:30, martes 18:30-20:00 · Selectivo varonil: lunes, miércoles y jueves 18:30-20:00 · Nuevos valores: martes y jueves 16:30-18:30', 'Adán Consuelo Palma', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Futbol Soccer Varonil', 'Fútbol Soccer', 'Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00', 'Baldomero Santiago Pedro', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Futbol Soccer Femenil', 'Fútbol Soccer', 'Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00', 'Baldomero Santiago Pedro', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Football Americano Varonil', 'Football Americano', 'Lunes a viernes 09:00-11:00', 'José Fabián García León', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Football Americano Femenil', 'Football Americano', 'Lunes a viernes 07:00-09:00', 'Brandao Ramírez Feltrín', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Tocho Flag', 'Tocho Flag', 'Lunes a viernes 15:30-17:30', 'Mario Josafat Piña Martínez', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Natación', 'Natación', 'Sábado y domingo 06:00-09:00', 'Utopía Mixiuhca', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Taekwondo', 'Taekwondo', 'Lunes a viernes: principiantes 14:00-15:30 · selectivos 15:30-17:00', 'Alexis Jaciel Jacinto Reséndiz', 2, 30, ARRAY[1,2,3,4]::integer[]),
    ('Karate Do', 'Karate Do', 'Lunes a viernes 11:00-14:00', 'Marcos Flores Cervantes', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Lucha Olímpica', 'Lucha Olímpica', 'Principiantes: lunes y miércoles 14:00-16:00 · Intermedios y avanzados: lunes a jueves 18:00-21:00', 'Alejandro Gallardo Ocampo', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Remo bajo techo', 'Remo bajo techo', 'Lunes a viernes 08:00-09:30, 09:30-11:00 y 15:00-18:00', 'Daniel Jurado Acevedo', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Fisicoconstructivismo', 'Fisicoconstructivismo', 'Lunes a viernes: principiantes 15:00-17:00 · avanzados 17:00-19:00', 'Oscar Osornio Esparza', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Tenis', 'Tenis', 'Lunes a viernes: nuevo ingreso 09:00-10:00 · principiantes 10:00-12:00 · avanzados 12:00-14:00', 'Oscar Castillo Ángeles', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Atletismo', 'Atletismo', 'Lunes a viernes 11:00-15:00 · sábado 08:00-12:00 (Zacatenco)', 'Ignacio Rentería Jiménez', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Acondicionamiento físico (con pesas)', 'Acondicionamiento físico', 'Lunes a viernes 08:00-15:00 y 15:00-21:00', 'Manuel E. Vázquez Córdoba', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Cardio', 'Cardio', 'Lunes a viernes 08:00-15:00', 'Guillermo Aguilar Ruiz', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('E-Sports', 'E-Sports', 'Lunes a viernes 10:00-14:00', 'Marco Antonio Moya Pacheco', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Animación (Cheerleading)', 'Animación (Cheerleading)', 'Lunes a viernes 16:00-18:00', 'Alejandro Cuadra Arellano', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Escolta', 'Escolta', 'Martes y jueves 15:00-16:00', 'Baldomero Santiago Pedro', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Boxeo', 'Boxeo', 'Lunes a viernes 11:00-15:00', 'Hugo Hazael Barrera', NULL::integer, 30, ARRAY[1,2,3,4]::integer[]),
    ('Ajedrez', 'Ajedrez', 'Lunes, miércoles y viernes 13:00-15:00 · sábado 10:00-12:00', 'Ignacio Rentería Jiménez', NULL::integer, 30, ARRAY[1,2,3,4]::integer[])
) AS datos(
    nombre,
    deporte_nombre,
    horario,
    instructor_nombre,
    coach_id,
    cupo_maximo,
    tipos_documento_requeridos
)
JOIN deporte AS d
    ON d.nombre = datos.deporte_nombre;

-- Crear autorizaciones para los coaches asignados en los datos iniciales.
INSERT INTO coach_deporte (coach_id, deporte_id)
SELECT DISTINCT coach_id, deporte_id
FROM actividad
WHERE coach_id IS NOT NULL;

SELECT count(*) AS actividades FROM actividad;
SELECT count(*) AS deportes FROM deporte;
SELECT count(*) AS autorizaciones_coach FROM coach_deporte;
SELECT count(*) AS tablas
FROM information_schema.tables
WHERE table_schema = 'public';
