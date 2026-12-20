ALTER SESSION SET CURRENT_SCHEMA = FIN_XBRL;

INSERT INTO entity (id, code, name, inn, ogrn, identifier_scheme, is_active)
VALUES (seq_entity.NEXTVAL, 'DEMO-BANK', 'Demo Bank JSC', '7707083893', '1027700132195',
        'http://www.cbr.ru/xbrl/id', 1);

INSERT INTO period (id, code, start_date, end_date, is_instant)
VALUES (seq_period.NEXTVAL, '2025Y', DATE '2025-01-01', DATE '2025-12-31', 0);

INSERT INTO taxonomy (id, code, name, version, entry_point_uri, namespace_uri, namespace_prefix, effective_from)
VALUES (
    seq_taxonomy.NEXTVAL,
    'FIN-SAMPLE',
    'Sample Financial Taxonomy',
    '1.0',
    'http://fin.local/taxonomy/sample/entry.xsd',
    'http://fin.local/taxonomy/sample',
    'fins',
    DATE '2025-01-01'
);

INSERT INTO taxonomy_element (id, taxonomy_id, name, qname, type_name, period_type, balance, is_abstract, is_nillable, substitution_group)
SELECT seq_taxonomy_element.NEXTVAL, t.id, v.name, v.qname, v.type_name, v.period_type, v.balance, v.is_abstract, v.is_nillable, v.sg
  FROM taxonomy t
 CROSS JOIN (
        SELECT 'Assets'            AS name, 'fins:Assets'            AS qname, 'xbrli:monetaryItemType' AS type_name, 'instant' AS period_type, 'debit'  AS balance, 0 AS is_abstract, 0 AS is_nillable, 'xbrli:item' AS sg FROM dual UNION ALL
        SELECT 'Liabilities',              'fins:Liabilities',              'xbrli:monetaryItemType', 'instant', 'credit', 0, 0, 'xbrli:item' FROM dual UNION ALL
        SELECT 'Equity',                   'fins:Equity',                   'xbrli:monetaryItemType', 'instant', 'credit', 0, 0, 'xbrli:item' FROM dual UNION ALL
        SELECT 'Revenue',                  'fins:Revenue',                  'xbrli:monetaryItemType', 'duration', 'credit', 0, 0, 'xbrli:item' FROM dual UNION ALL
        SELECT 'NetIncome',                'fins:NetIncome',                'xbrli:monetaryItemType', 'duration', 'credit', 0, 0, 'xbrli:item' FROM dual
      ) v
 WHERE t.code = 'FIN-SAMPLE';

INSERT INTO validation_rule (id, code, name, expression, rule_type, severity, form_code, depends_on, is_active, priority, taxonomy_id)
SELECT seq_validation_rule.NEXTVAL, v.code, v.name, v.expr, v.rtype, v.sev, v.fc, v.dep, 1, v.prio, t.id
  FROM taxonomy t
 CROSS JOIN (
        SELECT 'ARITH_BALANCE' AS code,
               'Assets = Liabilities + Equity' AS name,
               'fins:Assets == fins:Liabilities + fins:Equity' AS expr,
               'ARITH' AS rtype, 2 AS sev, 'BS' AS fc, NULL AS dep, 10 AS prio FROM dual
        UNION ALL
        SELECT 'CROSS_FORM',
               'BS Equity equals PL retained contribution',
               'BS.fins:Equity == PL.fins:NetIncome + prior.Equity',
               'CROSS_FORM', 2, NULL, 'ARITH_BALANCE', 20 FROM dual
        UNION ALL
        SELECT 'REQUIRED_CELL',
               'Revenue cell must be present',
               'EXISTS(PL.fins:Revenue)',
               'REQUIRED', 2, 'PL', NULL, 5 FROM dual
      ) v
 WHERE t.code = 'FIN-SAMPLE';

COMMIT;
