-- PASO 4. Permisos mínimos para el usuario de la API (ejecutar después de crear tablas y datos).
-- La API puede leer, insertar y actualizar. NO puede borrar filas, crear/borrar tablas ni tocar la configuración.
GRANT USAGE ON SCHEMA public TO app_servicios;
GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA public TO app_servicios;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO app_servicios;

-- La bitácora no se puede modificar desde la aplicación.
REVOKE UPDATE ON registro_acceso FROM app_servicios;