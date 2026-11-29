-- FIN_XBRL schema objects
ALTER SESSION SET CURRENT_SCHEMA = FIN_XBRL;

CREATE TABLE entity (
    id                NUMBER         NOT NULL,
    code              VARCHAR2(64)   NOT NULL,
    name              VARCHAR2(512)  NOT NULL,
    inn               VARCHAR2(12),
    ogrn              VARCHAR2(15),
    identifier_scheme VARCHAR2(256),
    is_active         NUMBER(1)      DEFAULT 1 NOT NULL,
    CONSTRAINT pk_entity PRIMARY KEY (id),
    CONSTRAINT uk_entity_code UNIQUE (code),
    CONSTRAINT ck_entity_active CHECK (is_active IN (0, 1))
);

CREATE SEQUENCE seq_entity START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE period (
    id         NUMBER        NOT NULL,
    code       VARCHAR2(64)  NOT NULL,
    start_date DATE          NOT NULL,
    end_date   DATE          NOT NULL,
    is_instant NUMBER(1)     DEFAULT 0 NOT NULL,
    CONSTRAINT pk_period PRIMARY KEY (id),
    CONSTRAINT uk_period_code UNIQUE (code),
    CONSTRAINT ck_period_instant CHECK (is_instant IN (0, 1))
);

CREATE SEQUENCE seq_period START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE taxonomy (
    id              NUMBER         NOT NULL,
    code            VARCHAR2(64)   NOT NULL,
    name            VARCHAR2(512)  NOT NULL,
    version         VARCHAR2(64)   NOT NULL,
    entry_point_uri VARCHAR2(1024) NOT NULL,
    namespace_uri    VARCHAR2(1024) NOT NULL,
    namespace_prefix VARCHAR2(64)   NOT NULL,
    effective_from  DATE           NOT NULL,
    CONSTRAINT pk_taxonomy PRIMARY KEY (id),
    CONSTRAINT uk_taxonomy_code UNIQUE (code)
);

CREATE SEQUENCE seq_taxonomy START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE taxonomy_element (
    id                 NUMBER         NOT NULL,
    taxonomy_id        NUMBER         NOT NULL,
    name               VARCHAR2(256)  NOT NULL,
    qname              VARCHAR2(512)  NOT NULL,
    type_name          VARCHAR2(256),
    period_type        VARCHAR2(16),
    balance            VARCHAR2(16),
    is_abstract        NUMBER(1)      DEFAULT 0 NOT NULL,
    is_nillable        NUMBER(1)      DEFAULT 0 NOT NULL,
    substitution_group VARCHAR2(256),
    CONSTRAINT pk_taxonomy_element PRIMARY KEY (id),
    CONSTRAINT fk_te_taxonomy FOREIGN KEY (taxonomy_id) REFERENCES taxonomy (id),
    CONSTRAINT ck_te_abstract CHECK (is_abstract IN (0, 1)),
    CONSTRAINT ck_te_nillable CHECK (is_nillable IN (0, 1))
);

CREATE SEQUENCE seq_taxonomy_element START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_te_taxonomy ON taxonomy_element (taxonomy_id);

CREATE TABLE report (
    id          NUMBER         NOT NULL,
    external_id RAW(16)        NOT NULL,
    code        VARCHAR2(64)   NOT NULL,
    title       VARCHAR2(512)  NOT NULL,
    entity_id   NUMBER         NOT NULL,
    period_id   NUMBER         NOT NULL,
    taxonomy_id NUMBER         NOT NULL,
    status      NUMBER         DEFAULT 0 NOT NULL,
    created_at  TIMESTAMP      DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at  TIMESTAMP,
    created_by  VARCHAR2(128),
    CONSTRAINT pk_report PRIMARY KEY (id),
    CONSTRAINT uk_report_external UNIQUE (external_id),
    CONSTRAINT fk_report_entity FOREIGN KEY (entity_id) REFERENCES entity (id),
    CONSTRAINT fk_report_period FOREIGN KEY (period_id) REFERENCES period (id),
    CONSTRAINT fk_report_taxonomy FOREIGN KEY (taxonomy_id) REFERENCES taxonomy (id)
);

CREATE SEQUENCE seq_report START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_report_entity ON report (entity_id);
CREATE INDEX ix_report_status ON report (status);

CREATE TABLE report_form (
    id        NUMBER         NOT NULL,
    report_id NUMBER         NOT NULL,
    form_code VARCHAR2(64)   NOT NULL,
    title     VARCHAR2(512)  NOT NULL,
    ordinal   NUMBER         DEFAULT 0 NOT NULL,
    CONSTRAINT pk_report_form PRIMARY KEY (id),
    CONSTRAINT fk_rf_report FOREIGN KEY (report_id) REFERENCES report (id)
);

CREATE SEQUENCE seq_report_form START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_rf_report ON report_form (report_id);

CREATE TABLE report_cell (
    id            NUMBER          NOT NULL,
    form_id       NUMBER          NOT NULL,
    row_code      VARCHAR2(64)    NOT NULL,
    column_code   VARCHAR2(64)    NOT NULL,
    concept_qname VARCHAR2(512),
    numeric_value NUMBER(28, 10),
    string_value  VARCHAR2(4000),
    decimals      NUMBER,
    unit_ref      VARCHAR2(64),
    context_ref   VARCHAR2(128),
    is_nil        NUMBER(1)       DEFAULT 0 NOT NULL,
    CONSTRAINT pk_report_cell PRIMARY KEY (id),
    CONSTRAINT fk_rc_form FOREIGN KEY (form_id) REFERENCES report_form (id),
    CONSTRAINT ck_rc_nil CHECK (is_nil IN (0, 1))
);

CREATE SEQUENCE seq_report_cell START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_rc_form ON report_cell (form_id);

CREATE TABLE validation_rule (
    id          NUMBER         NOT NULL,
    code        VARCHAR2(64)   NOT NULL,
    name        VARCHAR2(512)  NOT NULL,
    expression  VARCHAR2(4000) NOT NULL,
    rule_type   VARCHAR2(64)   NOT NULL,
    severity    NUMBER         DEFAULT 2 NOT NULL,
    form_code   VARCHAR2(64),
    depends_on  VARCHAR2(512),
    is_active   NUMBER(1)      DEFAULT 1 NOT NULL,
    priority    NUMBER         DEFAULT 100 NOT NULL,
    taxonomy_id NUMBER,
    CONSTRAINT pk_validation_rule PRIMARY KEY (id),
    CONSTRAINT uk_vr_code UNIQUE (code),
    CONSTRAINT fk_vr_taxonomy FOREIGN KEY (taxonomy_id) REFERENCES taxonomy (id),
    CONSTRAINT ck_vr_active CHECK (is_active IN (0, 1))
);

CREATE SEQUENCE seq_validation_rule START WITH 1 INCREMENT BY 1 NOCACHE;

CREATE TABLE validation_result (
    id          NUMBER    NOT NULL,
    report_id   NUMBER    NOT NULL,
    job_id      RAW(16)   NOT NULL,
    executed_at TIMESTAMP DEFAULT SYSTIMESTAMP NOT NULL,
    is_valid    NUMBER(1) DEFAULT 0 NOT NULL,
    CONSTRAINT pk_validation_result PRIMARY KEY (id),
    CONSTRAINT fk_vres_report FOREIGN KEY (report_id) REFERENCES report (id),
    CONSTRAINT ck_vres_valid CHECK (is_valid IN (0, 1))
);

CREATE SEQUENCE seq_validation_result START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_vres_report ON validation_result (report_id);

CREATE TABLE validation_finding (
    id        NUMBER         NOT NULL,
    result_id NUMBER         NOT NULL,
    rule_id   NUMBER         NOT NULL,
    rule_code VARCHAR2(64)   NOT NULL,
    message   VARCHAR2(4000) NOT NULL,
    severity  NUMBER         NOT NULL,
    form_code VARCHAR2(64),
    cell_ref  VARCHAR2(128),
    CONSTRAINT pk_validation_finding PRIMARY KEY (id),
    CONSTRAINT fk_vf_result FOREIGN KEY (result_id) REFERENCES validation_result (id),
    CONSTRAINT fk_vf_rule FOREIGN KEY (rule_id) REFERENCES validation_rule (id)
);

CREATE SEQUENCE seq_validation_finding START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_vf_result ON validation_finding (result_id);

CREATE TABLE build_job (
    id            NUMBER         NOT NULL,
    job_id        RAW(16)        NOT NULL,
    report_id     NUMBER         NOT NULL,
    job_type      VARCHAR2(64)   NOT NULL,
    status        NUMBER         DEFAULT 0 NOT NULL,
    created_at    TIMESTAMP      DEFAULT SYSTIMESTAMP NOT NULL,
    started_at    TIMESTAMP,
    finished_at   TIMESTAMP,
    created_by    VARCHAR2(128),
    error_message VARCHAR2(4000),
    node_id       VARCHAR2(128),
    attempt       NUMBER         DEFAULT 0 NOT NULL,
    payload_json  CLOB,
    CONSTRAINT pk_build_job PRIMARY KEY (id),
    CONSTRAINT uk_build_job_job_id UNIQUE (job_id),
    CONSTRAINT fk_bj_report FOREIGN KEY (report_id) REFERENCES report (id)
);

CREATE SEQUENCE seq_build_job START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE INDEX ix_build_job_job_id ON build_job (job_id);
CREATE INDEX ix_build_job_status ON build_job (status);

-- Cell row type for bulk save
CREATE OR REPLACE TYPE t_cell_row AS OBJECT (
    row_code      VARCHAR2(64),
    column_code   VARCHAR2(64),
    concept_qname VARCHAR2(512),
    numeric_value NUMBER(28, 10),
    string_value  VARCHAR2(4000),
    decimals      NUMBER,
    unit_ref      VARCHAR2(64),
    context_ref   VARCHAR2(128),
    is_nil        NUMBER(1)
);
/

CREATE OR REPLACE TYPE t_cell_tab AS TABLE OF t_cell_row;
/
