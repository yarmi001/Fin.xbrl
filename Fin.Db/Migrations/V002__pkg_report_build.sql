ALTER SESSION SET CURRENT_SCHEMA = FIN_XBRL;

CREATE OR REPLACE PACKAGE pkg_report_build AS
    PROCEDURE p_get_report(
        p_id     IN  NUMBER,
        o_cursor OUT SYS_REFCURSOR
    );

    PROCEDURE p_get_report_by_external(
        p_external_id IN  RAW,
        o_cursor      OUT SYS_REFCURSOR
    );

    PROCEDURE p_list_reports(
        p_entity_id IN  NUMBER,
        p_period_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    );

    PROCEDURE p_insert_report(
        p_external_id IN  RAW,
        p_code        IN  VARCHAR2,
        p_title       IN  VARCHAR2,
        p_entity_id   IN  NUMBER,
        p_period_id   IN  NUMBER,
        p_taxonomy_id IN  NUMBER,
        p_status      IN  NUMBER,
        p_created_by  IN  VARCHAR2,
        o_id          OUT NUMBER
    );

    PROCEDURE p_update_status(
        p_id     IN NUMBER,
        p_status IN NUMBER
    );

    PROCEDURE p_get_forms_cells(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    );

    PROCEDURE p_save_cells(
        p_form_id IN NUMBER,
        p_cells   IN t_cell_tab
    );

    PROCEDURE p_load_source_facts(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    );
END pkg_report_build;
/

CREATE OR REPLACE PACKAGE BODY pkg_report_build AS

    PROCEDURE p_get_report(
        p_id     IN  NUMBER,
        o_cursor OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT r.id, r.external_id, r.code, r.title,
                   r.entity_id, r.period_id, r.taxonomy_id,
                   r.status, r.created_at, r.updated_at, r.created_by,
                   e.code AS entity_code, e.name AS entity_name,
                   e.inn, e.ogrn, e.identifier_scheme, e.is_active,
                   p.code AS period_code, p.start_date, p.end_date, p.is_instant,
                   t.code AS taxonomy_code, t.name AS taxonomy_name, t.version,
                   t.entry_point_uri, t.namespace_uri, t.namespace_prefix, t.effective_from
              FROM report r
              JOIN entity e ON e.id = r.entity_id
              JOIN period p ON p.id = r.period_id
              JOIN taxonomy t ON t.id = r.taxonomy_id
             WHERE r.id = p_id;
    END p_get_report;

    PROCEDURE p_get_report_by_external(
        p_external_id IN  RAW,
        o_cursor      OUT SYS_REFCURSOR
    ) IS
        v_id NUMBER;
    BEGIN
        SELECT id INTO v_id FROM report WHERE external_id = p_external_id;
        p_get_report(v_id, o_cursor);
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            OPEN o_cursor FOR SELECT * FROM report WHERE 1 = 0;
    END p_get_report_by_external;

    PROCEDURE p_list_reports(
        p_entity_id IN  NUMBER,
        p_period_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT r.id, r.external_id, r.code, r.title,
                   r.entity_id, r.period_id, r.taxonomy_id,
                   r.status, r.created_at, r.updated_at, r.created_by
              FROM report r
             WHERE (p_entity_id IS NULL OR r.entity_id = p_entity_id)
               AND (p_period_id IS NULL OR r.period_id = p_period_id)
             ORDER BY r.created_at DESC;
    END p_list_reports;

    PROCEDURE p_insert_report(
        p_external_id IN  RAW,
        p_code        IN  VARCHAR2,
        p_title       IN  VARCHAR2,
        p_entity_id   IN  NUMBER,
        p_period_id   IN  NUMBER,
        p_taxonomy_id IN  NUMBER,
        p_status      IN  NUMBER,
        p_created_by  IN  VARCHAR2,
        o_id          OUT NUMBER
    ) IS
    BEGIN
        o_id := seq_report.NEXTVAL;
        INSERT INTO report (
            id, external_id, code, title, entity_id, period_id,
            taxonomy_id, status, created_at, created_by
        ) VALUES (
            o_id, p_external_id, p_code, p_title, p_entity_id, p_period_id,
            p_taxonomy_id, NVL(p_status, 0), SYSTIMESTAMP, p_created_by
        );
    END p_insert_report;

    PROCEDURE p_update_status(
        p_id     IN NUMBER,
        p_status IN NUMBER
    ) IS
    BEGIN
        UPDATE report
           SET status = p_status,
               updated_at = SYSTIMESTAMP
         WHERE id = p_id;
    END p_update_status;

    PROCEDURE p_get_forms_cells(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT f.id AS form_id, f.report_id, f.form_code, f.title AS form_title, f.ordinal,
                   c.id AS cell_id, c.row_code, c.column_code, c.concept_qname,
                   c.numeric_value, c.string_value, c.decimals,
                   c.unit_ref, c.context_ref, c.is_nil
              FROM report_form f
              LEFT JOIN report_cell c ON c.form_id = f.id
             WHERE f.report_id = p_report_id
             ORDER BY f.ordinal, c.row_code, c.column_code;
    END p_get_forms_cells;

    PROCEDURE p_save_cells(
        p_form_id IN NUMBER,
        p_cells   IN t_cell_tab
    ) IS
    BEGIN
        DELETE FROM report_cell WHERE form_id = p_form_id;

        IF p_cells IS NULL OR p_cells.COUNT = 0 THEN
            RETURN;
        END IF;

        FOR i IN 1 .. p_cells.COUNT LOOP
            INSERT INTO report_cell (
                id, form_id, row_code, column_code, concept_qname,
                numeric_value, string_value, decimals,
                unit_ref, context_ref, is_nil
            ) VALUES (
                seq_report_cell.NEXTVAL,
                p_form_id,
                p_cells(i).row_code,
                p_cells(i).column_code,
                p_cells(i).concept_qname,
                p_cells(i).numeric_value,
                p_cells(i).string_value,
                p_cells(i).decimals,
                p_cells(i).unit_ref,
                p_cells(i).context_ref,
                NVL(p_cells(i).is_nil, 0)
            );
        END LOOP;
    END p_save_cells;

    PROCEDURE p_load_source_facts(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    ) IS
    BEGIN
        -- Source facts for build: existing cells as input facts
        OPEN o_cursor FOR
            SELECT c.id, c.form_id, c.row_code, c.column_code, c.concept_qname,
                   c.numeric_value, c.string_value, c.decimals,
                   c.unit_ref, c.context_ref, c.is_nil,
                   f.form_code
              FROM report_cell c
              JOIN report_form f ON f.id = c.form_id
             WHERE f.report_id = p_report_id;
    END p_load_source_facts;

END pkg_report_build;
/
