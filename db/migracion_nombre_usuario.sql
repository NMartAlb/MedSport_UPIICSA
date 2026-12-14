

BEGIN;

-- Agrega los campos para separar nombres y apellidos.
ALTER TABLE public.usuario
    ADD COLUMN IF NOT EXISTS nombres varchar(120),
    ADD COLUMN IF NOT EXISTS primer_apellido varchar(120),
    ADD COLUMN IF NOT EXISTS segundo_apellido varchar(120);

-- Evita boletas duplicadas.
CREATE UNIQUE INDEX IF NOT EXISTS ux_usuario_boleta_unica
    ON public.usuario (boleta)
    WHERE boleta IS NOT NULL
      AND btrim(boleta) <> '';

COMMIT;
