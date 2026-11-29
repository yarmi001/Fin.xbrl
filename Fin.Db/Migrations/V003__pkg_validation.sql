ALTER SESSION SET CURRENT_SCHEMA = FIN_XBRL;

CREATE OR REPLACE PACKAGE pkg_validation AS
    PROCEDURE p_get_active_rules(
        p_taxonomy_id IN  NUMBER,
        o_cursor      OUT SYS_REFCURSOR
    );

    PROCEDURE p_save_result(
        p_report_id   IN  NUMBER,
        p_job_id      IN  RAW,
        p_executed_at IN  TIMESTAMP,
        p_is_valid    IN  NUMBER,
        o_id          OUT NUMBER
    );

    PROCEDURE p_save_finding(
        p_result_id IN NUMBER,
        p_rule_id   IN NUMBER,
        p_rule_code IN VARCHAR2,
        p_message   IN VARCHAR2,
        p_severity  IN NUMBER,
        p_form_code IN VARCHAR2,
        p_cell_ref  IN VARCHAR2,
        o_id        OUT NUMBER
    );
END pkg_validation;
/

CREATE OR REPLACE PACKAGE BODY pkg_validation AS

    PROCEDURE p_get_active_rules(
        p_taxonomy_id IN  NUMBER,
        o_cursor      OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT id, code, name, expression, rule_type, severity,
                   form_code, depends_on, is_active, priority, taxonomy_id
              FROM validation_rule
             WHERE is_active = 1
               AND (p_taxonomy_id IS NULL OR taxonomy_id IS NULL OR taxonomy_id = p_taxonomy_id)
             ORDER BY priority, id;
    END p_get_active_rules;

    PROCEDURE p_save_result(
        p_report_id   IN  NUMBER,
        p_job_id      IN  RAW,
        p_executed_at IN  TIMESTAMP,
        p_is_valid    IN  NUMBER,
        o_id          OUT NUMBER
    ) IS
    BEGIN
        o_id := seq_validation_result.NEXTVAL;
        INSERT INTO validation_result (
            id, report_id, job_id, executed_at, is_valid
        ) VALUES (
            o_id, p_report_id, p_job_id,
            NVL(p_executed_at, SYSTIMESTAMP),
            NVL(p_is_valid, 0)
        );
    END p_save_result;

    PROCEDURE p_save_finding(
        p_result_id IN NUMBER,
        p_rule_id   IN NUMBER,
        p_rule_code IN VARCHAR2,
        p_message   IN VARCHAR2,
        p_severity  IN NUMBER,
        p_form_code IN VARCHAR2,
        p_cell_ref  IN VARCHAR2,
        o_id        OUT NUMBER
    ) IS
    BEGIN
        o_id := seq_validation_finding.NEXTVAL;
        INSERT INTO validation_finding (
            id, result_id, rule_id, rule_code, message, severity, form_code, cell_ref
        ) VALUES (
            o_id, p_result_id, p_rule_id, p_rule_code, p_message,
            p_severity, p_form_code, p_cell_ref
        );
    END p_save_finding;

END pkg_validation;
/
