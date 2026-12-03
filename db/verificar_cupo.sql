CREATE FUNCTION verificar_cupo() RETURNS trigger AS $$
DECLARE
    v_cupo     integer;
    v_ocupados integer;
BEGIN
    IF NEW.cancelada THEN
        RETURN NEW;
    END IF;
    SELECT cupo_maximo INTO v_cupo FROM actividad WHERE id = NEW.actividad_id FOR UPDATE;
    SELECT count(*) INTO v_ocupados FROM inscripcion
        WHERE actividad_id = NEW.actividad_id AND NOT cancelada AND id <> COALESCE(NEW.id, 0);
    IF v_ocupados >= v_cupo THEN
        RAISE EXCEPTION 'La actividad ya no tiene cupo disponible.' USING ERRCODE = '23514';
    END IF;
    RETURN NEW;
END
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_inscripcion_cupo
    BEFORE INSERT OR UPDATE OF cancelada ON inscripcion
    FOR EACH ROW EXECUTE FUNCTION verificar_cupo();