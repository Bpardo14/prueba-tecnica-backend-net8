SET SERVEROUTPUT ON SIZE UNLIMITED
SET VERIFY OFF
SET FEEDBACK OFF

DECLARE
    c_iteraciones CONSTANT PLS_INTEGER := 3;

    v_cursor SYS_REFCURSOR;

    v_id DATOS.ID%TYPE;
    v_codigo DATOS.CODIGO%TYPE;
    v_secuencia DATOS.SECUENCIA%TYPE;
    v_fecha DATOS.FECHARECEPCION%TYPE;
    v_peso DATOS.PESO%TYPE;
    v_descripcion DATOS.DESCRIPCION%TYPE;
    v_total_codigo NUMBER;

    v_inicio NUMBER;
    v_tiempo NUMBER;
    v_filas NUMBER;

    v_acumulado_original NUMBER := 0;
    v_acumulado_optimizado NUMBER := 0;

    v_promedio_original NUMBER;
    v_promedio_optimizado NUMBER;

    PROCEDURE consumir_cursor(
        p_cursor IN OUT SYS_REFCURSOR,
        p_filas OUT NUMBER
    ) IS
    BEGIN
        p_filas := 0;

        LOOP
            FETCH p_cursor INTO
                v_id,
                v_codigo,
                v_secuencia,
                v_fecha,
                v_peso,
                v_descripcion,
                v_total_codigo;

            EXIT WHEN p_cursor%NOTFOUND;

            p_filas := p_filas + 1;
        END LOOP;

        CLOSE p_cursor;
    END consumir_cursor;

BEGIN
    DBMS_OUTPUT.PUT_LINE(
        'BENCHMARK SP_LISTAR'
    );

    DBMS_OUTPUT.PUT_LINE(
        'Iteraciones por version: ' || c_iteraciones
    );

    DBMS_OUTPUT.PUT_LINE(
        '----------------------------------------'
    );

    FOR i IN 1..c_iteraciones LOOP

        -- Consulta equivalente a la version original.
        v_inicio := DBMS_UTILITY.GET_TIME;

        OPEN v_cursor FOR
            SELECT
                d.ID,
                d.CODIGO,
                d.SECUENCIA,
                d.FECHARECEPCION,
                d.PESO,
                d.DESCRIPCION,
                PKG_DATOS.FN_TOTAL_POR_CODIGO(d.CODIGO)
                    AS TOTAL_CODIGO
            FROM DATOS d
            ORDER BY TO_CHAR(
                d.FECHARECEPCION,
                'YYYYMMDDHH24MISSFF6'
            ) DESC;

        consumir_cursor(v_cursor, v_filas);

        v_tiempo :=
            (DBMS_UTILITY.GET_TIME - v_inicio) / 100;

        v_acumulado_original :=
            v_acumulado_original + v_tiempo;

        DBMS_OUTPUT.PUT_LINE(
            'Original #' || i ||
            ' | Filas: ' || v_filas ||
            ' | Segundos: ' || v_tiempo
        );

        -- Procedimiento optimizado.
        v_inicio := DBMS_UTILITY.GET_TIME;

        PKG_DATOS.SP_LISTAR(
            p_codigo => NULL,
            p_cursor => v_cursor
        );

        consumir_cursor(v_cursor, v_filas);

        v_tiempo :=
            (DBMS_UTILITY.GET_TIME - v_inicio) / 100;

        v_acumulado_optimizado :=
            v_acumulado_optimizado + v_tiempo;

        DBMS_OUTPUT.PUT_LINE(
            'Optimizado #' || i ||
            ' | Filas: ' || v_filas ||
            ' | Segundos: ' || v_tiempo
        );

    END LOOP;

    v_promedio_original :=
        v_acumulado_original / c_iteraciones;

    v_promedio_optimizado :=
        v_acumulado_optimizado / c_iteraciones;

    DBMS_OUTPUT.PUT_LINE(
        '----------------------------------------'
    );

    DBMS_OUTPUT.PUT_LINE(
        'Promedio original: ' ||
        ROUND(v_promedio_original, 3) || ' s'
    );

    DBMS_OUTPUT.PUT_LINE(
        'Promedio optimizado: ' ||
        ROUND(v_promedio_optimizado, 3) || ' s'
    );

    IF v_promedio_original > 0 THEN

        DBMS_OUTPUT.PUT_LINE(
            'Reduccion porcentual: ' ||
            ROUND(
                (1 - v_promedio_optimizado /
                    v_promedio_original) * 100,
                2
            ) || '%'
        );

    END IF;

    IF v_promedio_optimizado > 0 THEN

        DBMS_OUTPUT.PUT_LINE(
            'Factor de mejora: ' ||
            ROUND(
                v_promedio_original /
                v_promedio_optimizado,
                2
            ) || 'x'
        );

    END IF;

END;
/

SET FEEDBACK ON