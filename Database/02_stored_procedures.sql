-- =============================================================================
-- Viamatica ISP - Funciones y Procedimientos Almacenados PL/pgSQL (PostgreSQL 16)
-- =============================================================================

-- 1. fn_generate_next_turn
-- Genera atómicamente el código de turno de 6 caracteres (2 letras de attention_type_id + 4 dígitos secuenciales)
-- utilizando bloqueo de fila (FOR UPDATE) sobre attention_types para evitar condiciones de carrera entre gestores.
CREATE OR REPLACE FUNCTION fn_generate_next_turn(
    p_attention_type_id VARCHAR(2),
    p_cash_id INT,
    p_user_gestor_id INT
)
RETURNS TABLE (
    turn_id INT,
    description VARCHAR(6),
    turn_date TIMESTAMPTZ,
    cash_id INT,
    user_gestor_id INT,
    attention_type_id VARCHAR(2),
    status_id VARCHAR(3),
    attended_by_user_id INT,
    is_deleted BOOLEAN
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_prefix VARCHAR(2);
    v_cash_active BOOLEAN;
    v_next_seq INT;
    v_code VARCHAR(6);
BEGIN
    v_prefix := UPPER(TRIM(p_attention_type_id));

    SELECT at.attention_type_id
      INTO v_prefix
      FROM attention_types at
     WHERE at.attention_type_id = v_prefix
       AND at.is_deleted = FALSE
       FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'ISP_ERR:El tipo de atención % no existe o está inactivo.', p_attention_type_id;
    END IF;

    SELECT c.active
      INTO v_cash_active
      FROM cashes c
     WHERE c.cash_id = p_cash_id
       AND c.is_deleted = FALSE;

    IF NOT FOUND OR v_cash_active = FALSE THEN
        RAISE EXCEPTION 'ISP_ERR:La caja seleccionada no existe o se encuentra inactiva.';
    END IF;

    SELECT COALESCE(MAX(CAST(SUBSTRING(t.description FROM 3 FOR 4) AS INT)), 0) + 1
      INTO v_next_seq
      FROM turns t
     WHERE t.attention_type_id = v_prefix
       AND t.description ~ '^[A-Z]{2}[0-9]{4}$';

    IF v_next_seq > 9999 THEN
        RAISE EXCEPTION 'ISP_ERR:Se alcanzó el límite de numeración (9999) para el tipo %.', v_prefix;
    END IF;

    v_code := v_prefix || LPAD(v_next_seq::TEXT, 4, '0');

    RETURN QUERY
    INSERT INTO turns (
        description,
        turn_date,
        cash_id,
        user_gestor_id,
        attention_type_id,
        status_id,
        attended_by_user_id,
        is_deleted
    )
    VALUES (
        v_code,
        NOW(),
        p_cash_id,
        p_user_gestor_id,
        v_prefix,
        'PEN',
        NULL,
        FALSE
    )
    RETURNING
        turns.turn_id,
        turns.description,
        turns.turn_date,
        turns.cash_id,
        turns.user_gestor_id,
        turns.attention_type_id,
        turns.status_id,
        turns.attended_by_user_id,
        turns.is_deleted;
END;
$$;

-- 2. fn_get_welcome_summary
-- Retorna el resumen diario de turnos según el rol del usuario autenticado
-- (CAJERO: atendidos por él / en cola de su caja; GESTOR: creados por él; ADMIN: global).
CREATE OR REPLACE FUNCTION fn_get_welcome_summary(
    p_user_id INT,
    p_rol_name VARCHAR(20)
)
RETURNS TABLE (
    attended_today BIGINT,
    pending_today BIGINT,
    total_today BIGINT
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_role VARCHAR(20) := UPPER(TRIM(p_rol_name));
    v_start TIMESTAMPTZ := ( date_trunc('day', NOW() AT TIME ZONE 'America/Guayaquil') AT TIME ZONE 'America/Guayaquil' );
    v_end TIMESTAMPTZ := v_start + INTERVAL '1 day';
BEGIN
    IF v_role = 'CAJERO' THEN
        RETURN QUERY
        SELECT
            COUNT(*) FILTER (WHERE t.attended_by_user_id = p_user_id AND t.status_id = 'ATE')::BIGINT,
            COUNT(*) FILTER (
                WHERE t.status_id IN ('PEN', 'EAT')
                  AND EXISTS (SELECT 1 FROM user_cashes uc WHERE uc.user_id = p_user_id AND uc.cash_id = t.cash_id)
            )::BIGINT,
            COUNT(*) FILTER (
                WHERE t.attended_by_user_id = p_user_id
                   OR EXISTS (SELECT 1 FROM user_cashes uc WHERE uc.user_id = p_user_id AND uc.cash_id = t.cash_id)
            )::BIGINT
        FROM turns t
        WHERE t.is_deleted = FALSE
          AND t.turn_date >= v_start
          AND t.turn_date < v_end;
    ELSIF v_role = 'GESTOR' THEN
        RETURN QUERY
        SELECT
            COUNT(*) FILTER (WHERE t.status_id = 'ATE')::BIGINT,
            COUNT(*) FILTER (WHERE t.status_id IN ('PEN', 'EAT'))::BIGINT,
            COUNT(*)::BIGINT
        FROM turns t
        WHERE t.is_deleted = FALSE
          AND t.user_gestor_id = p_user_id
          AND t.turn_date >= v_start
          AND t.turn_date < v_end;
    ELSE
        RETURN QUERY
        SELECT
            COUNT(*) FILTER (WHERE t.status_id = 'ATE')::BIGINT,
            COUNT(*) FILTER (WHERE t.status_id IN ('PEN', 'EAT'))::BIGINT,
            COUNT(*)::BIGINT
        FROM turns t
        WHERE t.is_deleted = FALSE
          AND t.turn_date >= v_start
          AND t.turn_date < v_end;
    END IF;
END;
$$;

-- 3. fn_get_admin_dashboard_metrics
-- Consolida en JSONB todas las métricas de usuarios, actividad por cajas, cajeros, gestores y series diarias
-- filtradas por rango de fechas en zona horaria comercial (America/Guayaquil).
CREATE OR REPLACE FUNCTION fn_get_admin_dashboard_metrics(
    p_start_date DATE,
    p_end_date DATE
)
RETURNS JSONB
LANGUAGE plpgsql
AS $$
DECLARE
    v_start TIMESTAMPTZ := (p_start_date::TIMESTAMP AT TIME ZONE 'America/Guayaquil');
    v_end TIMESTAMPTZ := ((p_end_date + 1)::TIMESTAMP AT TIME ZONE 'America/Guayaquil');
    v_users JSONB;
    v_totals JSONB;
    v_by_role JSONB;
    v_cashes JSONB;
    v_cashiers JSONB;
    v_gestores JSONB;
    v_turns_by_day JSONB;
    v_turns_by_status JSONB;
BEGIN
    SELECT jsonb_build_object(
        'total', COUNT(*),
        'sessionActive', COUNT(*) FILTER (WHERE u.is_session_active = TRUE),
        'sessionInactive', COUNT(*) FILTER (WHERE u.is_session_active = FALSE),
        'active', COUNT(*) FILTER (WHERE u.status_id = 'ACT'),
        'inactive', COUNT(*) FILTER (WHERE u.status_id = 'INA'),
        'blocked', COUNT(*) FILTER (WHERE u.status_id = 'BLO'),
        'pending', COUNT(*) FILTER (WHERE u.status_id = 'PEN'),
        'createdInRange', COUNT(*) FILTER (WHERE u.creation_date >= v_start AND u.creation_date < v_end)
    )
    INTO v_users
    FROM users u
    WHERE u.is_deleted = FALSE;

    SELECT jsonb_build_object(
        'turnsTotal', (SELECT COUNT(*) FROM turns t WHERE t.is_deleted = FALSE AND t.turn_date >= v_start AND t.turn_date < v_end),
        'turnsAttended', (SELECT COUNT(*) FROM turns t WHERE t.is_deleted = FALSE AND t.status_id = 'ATE' AND t.turn_date >= v_start AND t.turn_date < v_end),
        'contractsCreated', (SELECT COUNT(*) FROM contracts c WHERE c.is_deleted = FALSE AND c.start_date >= v_start AND c.start_date < v_end),
        'paymentsAmount', COALESCE((SELECT SUM(p.amount) FROM payments p WHERE p.is_deleted = FALSE AND p.payment_date >= v_start AND p.payment_date < v_end), 0)
    )
    INTO v_totals;

    SELECT COALESCE(jsonb_agg(jsonb_build_object('role', r.rol_name, 'total', COALESCE(cnt.total, 0)) ORDER BY r.rol_id), '[]'::JSONB)
    INTO v_by_role
    FROM roles r
    LEFT JOIN (
        SELECT u.rol_id, COUNT(*) AS total
        FROM users u
        WHERE u.is_deleted = FALSE
        GROUP BY u.rol_id
    ) cnt ON cnt.rol_id = r.rol_id;

    SELECT COALESCE(jsonb_agg(jsonb_build_object(
        'cashId', c.cash_id,
        'description', c.cash_description,
        'active', c.active,
        'isOpen', c.active_user_id IS NOT NULL,
        'activeUsername', au.username,
        'assignedCashiers', (SELECT COUNT(*) FROM user_cashes uc WHERE uc.cash_id = c.cash_id),
        'turnsTotal', COALESCE(tc.total, 0),
        'turnsAttended', COALESCE(tc.attended, 0)
    ) ORDER BY c.cash_id), '[]'::JSONB)
    INTO v_cashes
    FROM cashes c
    LEFT JOIN users au ON au.user_id = c.active_user_id
    LEFT JOIN (
        SELECT t.cash_id,
               COUNT(*) AS total,
               COUNT(*) FILTER (WHERE t.status_id = 'ATE') AS attended
        FROM turns t
        WHERE t.is_deleted = FALSE AND t.turn_date >= v_start AND t.turn_date < v_end
        GROUP BY t.cash_id
    ) tc ON tc.cash_id = c.cash_id
    WHERE c.is_deleted = FALSE;

    SELECT COALESCE(jsonb_agg(jsonb_build_object(
        'userId', u.user_id,
        'username', u.username,
        'statusId', u.status_id,
        'isSessionActive', u.is_session_active,
        'cashes', (
            SELECT STRING_AGG(ca.cash_description, ', ' ORDER BY ca.cash_id)
            FROM user_cashes uc
            JOIN cashes ca ON ca.cash_id = uc.cash_id AND ca.is_deleted = FALSE
            WHERE uc.user_id = u.user_id
        ),
        'turnsAttended', COALESCE(ta.attended, 0)
    ) ORDER BY COALESCE(ta.attended, 0) DESC, u.username), '[]'::JSONB)
    INTO v_cashiers
    FROM users u
    JOIN roles r ON r.rol_id = u.rol_id AND r.rol_name = 'CAJERO'
    LEFT JOIN (
        SELECT t.attended_by_user_id AS user_id, COUNT(*) AS attended
        FROM turns t
        WHERE t.is_deleted = FALSE AND t.status_id = 'ATE' AND t.turn_date >= v_start AND t.turn_date < v_end
        GROUP BY t.attended_by_user_id
    ) ta ON ta.user_id = u.user_id
    WHERE u.is_deleted = FALSE;

    SELECT COALESCE(jsonb_agg(jsonb_build_object(
        'userId', u.user_id,
        'username', u.username,
        'statusId', u.status_id,
        'isSessionActive', u.is_session_active,
        'turnsCreated', COALESCE(tg.created_turns, 0),
        'usersCreated', COALESCE(ug.created_users, 0)
    ) ORDER BY COALESCE(tg.created_turns, 0) DESC, u.username), '[]'::JSONB)
    INTO v_gestores
    FROM users u
    JOIN roles r ON r.rol_id = u.rol_id AND r.rol_name = 'GESTOR'
    LEFT JOIN (
        SELECT t.user_gestor_id AS user_id, COUNT(*) AS created_turns
        FROM turns t
        WHERE t.is_deleted = FALSE AND t.turn_date >= v_start AND t.turn_date < v_end
        GROUP BY t.user_gestor_id
    ) tg ON tg.user_id = u.user_id
    LEFT JOIN (
        SELECT uc.user_create AS user_id, COUNT(*) AS created_users
        FROM users uc
        WHERE uc.is_deleted = FALSE AND uc.creation_date >= v_start AND uc.creation_date < v_end
        GROUP BY uc.user_create
    ) ug ON ug.user_id = u.user_id
    WHERE u.is_deleted = FALSE;

    SELECT COALESCE(jsonb_agg(jsonb_build_object(
        'date', gs.day_ts::DATE::TEXT,
        'total', COALESCE(td.total, 0),
        'attended', COALESCE(td.attended, 0)
    ) ORDER BY gs.day_ts), '[]'::JSONB)
    INTO v_turns_by_day
    FROM generate_series(p_start_date::TIMESTAMP, p_end_date::TIMESTAMP, INTERVAL '1 day') AS gs(day_ts)
    LEFT JOIN (
        SELECT ((t.turn_date AT TIME ZONE 'America/Guayaquil')::DATE) AS day,
               COUNT(*) AS total,
               COUNT(*) FILTER (WHERE t.status_id = 'ATE') AS attended
        FROM turns t
        WHERE t.is_deleted = FALSE AND t.turn_date >= v_start AND t.turn_date < v_end
        GROUP BY 1
    ) td ON td.day = gs.day_ts::DATE;

    SELECT COALESCE(jsonb_agg(jsonb_build_object(
        'status', s.description,
        'total', COALESCE(ts.total, 0)
    ) ORDER BY s.status_id), '[]'::JSONB)
    INTO v_turns_by_status
    FROM attention_statuses s
    LEFT JOIN (
        SELECT t.status_id, COUNT(*) AS total
        FROM turns t
        WHERE t.is_deleted = FALSE AND t.turn_date >= v_start AND t.turn_date < v_end
        GROUP BY t.status_id
    ) ts ON ts.status_id = s.status_id;

    RETURN jsonb_build_object(
        'users', v_users,
        'totals', v_totals,
        'usersByRole', v_by_role,
        'cashes', v_cashes,
        'cashiers', v_cashiers,
        'gestores', v_gestores,
        'turnsByDay', v_turns_by_day,
        'turnsByStatus', v_turns_by_status
    );
END;
$$;
