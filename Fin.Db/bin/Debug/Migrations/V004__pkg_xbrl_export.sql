ALTER SESSION SET CURRENT_SCHEMA = FIN_XBRL;

CREATE OR REPLACE PACKAGE pkg_xbrl_export AS
    PROCEDURE p_get_facts_for_instance(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    );

    PROCEDURE p_get_taxonomy(
        p_id     IN  NUMBER,
        o_cursor OUT SYS_REFCURSOR
    );

    PROCEDURE p_get_elements(
        p_taxonomy_id IN  NUMBER,
        o_cursor      OUT SYS_REFCURSOR
    );

    PROCEDURE p_get_taxonomy_by_code(
        p_code   IN  VARCHAR2,
        o_cursor OUT SYS_REFCURSOR
    );
END pkg_xbrl_export;
/

CREATE OR REPLACE PACKAGE BODY pkg_xbrl_export AS

    PROCEDURE p_get_facts_for_instance(
        p_report_id IN  NUMBER,
        o_cursor    OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT c.id, c.form_id, c.row_code, c.column_code, c.concept_qname,
                   c.numeric_value, c.string_value, c.decimals,
                   c.unit_ref, c.context_ref, c.is_nil,
                   f.form_code,
                   r.entity_id, r.period_id, r.taxonomy_id
              FROM report_cell c
              JOIN report_form f ON f.id = c.form_id
              JOIN report r ON r.id = f.report_id
             WHERE r.id = p_report_id
               AND c.concept_qname IS NOT NULL
             ORDER BY f.ordinal, c.row_code, c.column_code;
    END p_get_facts_for_instance;

    PROCEDURE p_get_taxonomy(
        p_id     IN  NUMBER,
        o_cursor OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT id, code, name, version, entry_point_uri,
                   namespace_uri, namespace_prefix, effective_from
              FROM taxonomy
             WHERE id = p_id;
    END p_get_taxonomy;

    PROCEDURE p_get_taxonomy_by_code(
        p_code   IN  VARCHAR2,
        o_cursor OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT id, code, name, version, entry_point_uri,
                   namespace_uri, namespace_prefix, effective_from
              FROM taxonomy
             WHERE code = p_code;
    END p_get_taxonomy_by_code;

    PROCEDURE p_get_elements(
        p_taxonomy_id IN  NUMBER,
        o_cursor      OUT SYS_REFCURSOR
    ) IS
    BEGIN
        OPEN o_cursor FOR
            SELECT id, taxonomy_id, name, qname, type_name, period_type,
                   balance, is_abstract, is_nillable, substitution_group
              FROM taxonomy_element
             WHERE taxonomy_id = p_taxonomy_id
             ORDER BY name;
    END p_get_elements;

END pkg_xbrl_export;
/
