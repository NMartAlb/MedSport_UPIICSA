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
  ('Certificado médico', 'Certificado médico para el nuevo ingreso al servicio médico.', 'NuevoIngresoMedico');

-- cupo_maximo = 30 es provisional: el cartel no lo indica. El administrador lo ajusta por actividad.
-- coach_id queda vacío: cada coach real se liga después desde la pantalla de administración.
INSERT INTO actividad (nombre, tipo, horario, instructor_nombre, coach_id, cupo_maximo, tipos_documento_requeridos) VALUES
  ('Básquetbol Nuevos Valores', 'Deportiva', 'Lunes a viernes (horario por confirmar)', 'Rodolfo Gutiérrez Martínez', NULL, 30, ARRAY[1,2,3,4]),
  ('Básquetbol Selecciones', 'Deportiva', 'Lunes a viernes 09:00-12:00 · martes y jueves 14:00-16:00', 'Marcos Bautista López', 2, 30, ARRAY[1,2,3,4]),
  ('Voleibol', 'Deportiva', 'Selectivo femenil: lunes y miércoles 16:30-18:30, martes 18:30-20:00 · Selectivo varonil: lunes, miércoles y jueves 18:30-20:00 · Nuevos valores: martes y jueves 16:30-18:30', 'Adán Consuelo Palma', NULL, 30, ARRAY[1,2,3,4]),
  ('Futbol Soccer Varonil', 'Deportiva', 'Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00', 'Baldomero Santiago Pedro', NULL, 30, ARRAY[1,2,3,4]),
  ('Futbol Soccer Femenil', 'Deportiva', 'Lunes a viernes 13:00-15:30 · martes, miércoles y jueves 11:00-13:00', 'Baldomero Santiago Pedro', NULL, 30, ARRAY[1,2,3,4]),
  ('Football Americano Varonil', 'Deportiva', 'Lunes a viernes 09:00-11:00', 'José Fabián García León', NULL, 30, ARRAY[1,2,3,4]),
  ('Football Americano Femenil', 'Deportiva', 'Lunes a viernes 07:00-09:00', 'Brandao Ramírez Feltrín', NULL, 30, ARRAY[1,2,3,4]),
  ('Tocho Flag', 'Deportiva', 'Lunes a viernes 15:30-17:30', 'Mario Josafat Piña Martínez', NULL, 30, ARRAY[1,2,3,4]),
  ('Natación', 'Deportiva', 'Sábado y domingo 06:00-09:00', 'Utopía Mixiuhca', NULL, 30, ARRAY[1,2,3,4]),
  ('Taekwondo', 'Deportiva', 'Lunes a viernes: principiantes 14:00-15:30 · selectivos 15:30-17:00', 'Alexis Jaciel Jacinto Reséndiz', 2, 30, ARRAY[1,2,3,4]),
  ('Karate Do', 'Deportiva', 'Lunes a viernes 11:00-14:00', 'Marcos Flores Cervantes', NULL, 30, ARRAY[1,2,3,4]),
  ('Lucha Olímpica', 'Deportiva', 'Principiantes: lunes y miércoles 14:00-16:00 · Intermedios y avanzados: lunes a jueves 18:00-21:00', 'Alejandro Gallardo Ocampo', NULL, 30, ARRAY[1,2,3,4]),
  ('Remo bajo techo', 'Deportiva', 'Lunes a viernes 08:00-09:30, 09:30-11:00 y 15:00-18:00', 'Daniel Jurado Acevedo', NULL, 30, ARRAY[1,2,3,4]),
  ('Fisicoconstructivismo', 'Deportiva', 'Lunes a viernes: principiantes 15:00-17:00 · avanzados 17:00-19:00', 'Oscar Osornio Esparza', NULL, 30, ARRAY[1,2,3,4]),
  ('Tenis', 'Deportiva', 'Lunes a viernes: nuevo ingreso 09:00-10:00 · principiantes 10:00-12:00 · avanzados 12:00-14:00', 'Oscar Castillo Ángeles', NULL, 30, ARRAY[1,2,3,4]),
  ('Atletismo', 'Deportiva', 'Lunes a viernes 11:00-15:00 · sábado 08:00-12:00 (Zacatenco)', 'Ignacio Rentería Jiménez', NULL, 30, ARRAY[1,2,3,4]),
  ('Acondicionamiento físico (con pesas)', 'Deportiva', 'Lunes a viernes 08:00-15:00 y 15:00-21:00', 'Manuel E. Vázquez Córdoba', NULL, 30, ARRAY[1,2,3,4]),
  ('Cardio', 'Deportiva', 'Lunes a viernes 08:00-15:00', 'Guillermo Aguilar Ruiz', NULL, 30, ARRAY[1,2,3,4]),
  ('E-Sports', 'Deportiva', 'Lunes a viernes 10:00-14:00', 'Marco Antonio Moya Pacheco', NULL, 30, ARRAY[1,2,3,4]),
  ('Animación (Cheerleading)', 'Deportiva', 'Lunes a viernes 16:00-18:00', 'Alejandro Cuadra Arellano', NULL, 30, ARRAY[1,2,3,4]),
  ('Escolta', 'Deportiva', 'Martes y jueves 15:00-16:00', 'Baldomero Santiago Pedro', NULL, 30, ARRAY[1,2,3,4]),
  ('Boxeo', 'Deportiva', 'Lunes a viernes 11:00-15:00', 'Hugo Hazael Barrera', NULL, 30, ARRAY[1,2,3,4]),
  ('Ajedrez', 'Deportiva', 'Lunes, miércoles y viernes 13:00-15:00 · sábado 10:00-12:00', 'Ignacio Rentería Jiménez', NULL, 30, ARRAY[1,2,3,4]);


SELECT count(*) AS actividades FROM actividad;
SELECT count(*) AS tablas FROM information_schema.tables WHERE table_schema = 'public';