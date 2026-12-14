BEGIN;

-- Permitir el nuevo contexto en los tipos de documento.
ALTER TABLE tipo_documento
    DROP CONSTRAINT tipo_documento_contexto_check;

ALTER TABLE tipo_documento
    ADD CONSTRAINT tipo_documento_contexto_check
    CHECK (
        contexto IN (
            'Actividad',
            'NuevoIngresoMedico',
            'AfiliacionMedica'
        )
    );

-- Permitir el nuevo contexto en los documentos.
ALTER TABLE documento
    DROP CONSTRAINT documento_contexto_check;

ALTER TABLE documento
    ADD CONSTRAINT documento_contexto_check
    CHECK (
        contexto IN (
            'Actividad',
            'NuevoIngresoMedico',
            'AfiliacionMedica'
        )
    );

-- Agregar el tipo sin duplicarlo si el script se vuelve a ejecutar.
INSERT INTO tipo_documento (nombre, descripcion, contexto)
SELECT
    'Constancia de vigencia de derechos IMSS',
    'Constancia vigente de vigencia de derechos del IMSS para el expediente de afiliación médica.',
    'AfiliacionMedica'
WHERE NOT EXISTS (
    SELECT 1
    FROM tipo_documento
    WHERE nombre = 'Constancia de vigencia de derechos IMSS'
      AND contexto = 'AfiliacionMedica'
);

COMMIT;