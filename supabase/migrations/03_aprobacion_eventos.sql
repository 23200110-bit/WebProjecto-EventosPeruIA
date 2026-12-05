-- US-016 (ampliación): revisión previa de eventos por el administrador.
-- Asegura que la base acepte los estados y acciones nuevas sin perder los valores que ya existan.
-- Se puede ejecutar más de una vez.

do $$
declare
    r record;
    permitidos text[];
begin
    -- 1) eventos.estado_moderacion: PendienteRevision, Aprobado, Rechazado, Suspendido, Retirado
    for r in
        select c.conname from pg_constraint c
        where c.conrelid = 'public.eventos'::regclass and c.contype = 'c'
          and pg_get_constraintdef(c.oid) ilike '%estado_moderacion%'
    loop
        execute format('alter table public.eventos drop constraint %I', r.conname);
    end loop;
    select array_agg(distinct v) into permitidos from (
        select unnest(array['PendienteRevision','Aprobado','Rechazado','Suspendido','Retirado']) v
        union select estado_moderacion from public.eventos where estado_moderacion is not null
    ) t;
    execute format('alter table public.eventos add constraint ck_eventos_estado_moderacion check (estado_moderacion = any (%L::text[]))', permitidos);

    -- 2) acciones_moderacion.tipo_accion: agrega AprobarEvento y RechazarEvento
    for r in
        select c.conname from pg_constraint c
        where c.conrelid = 'public.acciones_moderacion'::regclass and c.contype = 'c'
          and pg_get_constraintdef(c.oid) ilike '%tipo_accion%'
    loop
        execute format('alter table public.acciones_moderacion drop constraint %I', r.conname);
    end loop;
    select array_agg(distinct v) into permitidos from (
        select unnest(array['BloquearUsuario','ReactivarUsuario','SuspenderEvento','RetirarEvento',
                            'AprobarEvento','RechazarEvento']) v
        union select tipo_accion from public.acciones_moderacion where tipo_accion is not null
    ) t;
    execute format('alter table public.acciones_moderacion add constraint ck_acciones_moderacion_tipo check (tipo_accion = any (%L::text[]))', permitidos);
end $$;

-- Los eventos ya existentes se quedan como están (Aprobado); solo los nuevos pasan por revisión.
