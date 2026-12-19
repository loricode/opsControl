CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE data_sources (
        id uuid NOT NULL,
        code character varying(32) NOT NULL,
        name character varying(120) NOT NULL,
        kind character varying(32) NOT NULL,
        is_active boolean NOT NULL,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone,
        CONSTRAINT pk_data_sources PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE incidents (
        id uuid NOT NULL,
        title character varying(200) NOT NULL,
        rule_code character varying(16) NOT NULL,
        source_id uuid NOT NULL,
        status character varying(32) NOT NULL,
        assigned_to character varying(120),
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone,
        CONSTRAINT pk_incidents PRIMARY KEY (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE import_batches (
        id uuid NOT NULL,
        data_source_id uuid NOT NULL,
        file_name character varying(260) NOT NULL,
        uploaded_by character varying(120) NOT NULL,
        status character varying(32) NOT NULL,
        total_rows integer NOT NULL,
        invalid_rows integer NOT NULL,
        rejection_reason character varying(500),
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone,
        CONSTRAINT pk_import_batches PRIMARY KEY (id),
        CONSTRAINT fk_import_batches_data_sources_data_source_id FOREIGN KEY (data_source_id) REFERENCES data_sources (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE validation_rules (
        id uuid NOT NULL,
        data_source_id uuid NOT NULL,
        code character varying(16) NOT NULL,
        description character varying(300) NOT NULL,
        is_enabled boolean NOT NULL,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone,
        CONSTRAINT pk_validation_rules PRIMARY KEY (id),
        CONSTRAINT fk_validation_rules_data_sources_data_source_id FOREIGN KEY (data_source_id) REFERENCES data_sources (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE incident_events (
        id uuid NOT NULL,
        incident_id uuid NOT NULL,
        description character varying(200) NOT NULL,
        status character varying(32) NOT NULL,
        actor_name character varying(120) NOT NULL,
        comment character varying(2000),
        occurred_at timestamp with time zone NOT NULL,
        CONSTRAINT pk_incident_events PRIMARY KEY (id),
        CONSTRAINT fk_incident_events_incidents_incident_id FOREIGN KEY (incident_id) REFERENCES incidents (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE import_records (
        id uuid NOT NULL,
        import_batch_id uuid NOT NULL,
        row_number integer NOT NULL,
        key character varying(64) NOT NULL,
        values jsonb NOT NULL,
        has_errors boolean NOT NULL,
        CONSTRAINT pk_import_records PRIMARY KEY (id),
        CONSTRAINT fk_import_records_import_batches_import_batch_id FOREIGN KEY (import_batch_id) REFERENCES import_batches (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE reconciliation_runs (
        id uuid NOT NULL,
        sales_batch_id uuid NOT NULL,
        billing_batch_id uuid NOT NULL,
        tolerance numeric(18,2) NOT NULL,
        created_at timestamp with time zone NOT NULL,
        updated_at timestamp with time zone,
        CONSTRAINT pk_reconciliation_runs PRIMARY KEY (id),
        CONSTRAINT fk_reconciliation_runs_import_batches_billing_batch_id FOREIGN KEY (billing_batch_id) REFERENCES import_batches (id) ON DELETE RESTRICT,
        CONSTRAINT fk_reconciliation_runs_import_batches_sales_batch_id FOREIGN KEY (sales_batch_id) REFERENCES import_batches (id) ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE validation_issues (
        id uuid NOT NULL,
        import_batch_id uuid NOT NULL,
        import_record_id uuid NOT NULL,
        row_number integer NOT NULL,
        rule_code character varying(16) NOT NULL,
        "column" character varying(64) NOT NULL,
        value character varying(500),
        message character varying(500) NOT NULL,
        CONSTRAINT pk_validation_issues PRIMARY KEY (id),
        CONSTRAINT fk_validation_issues_import_batches_import_batch_id FOREIGN KEY (import_batch_id) REFERENCES import_batches (id) ON DELETE CASCADE,
        CONSTRAINT fk_validation_issues_import_records_import_record_id FOREIGN KEY (import_record_id) REFERENCES import_records (id)
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE TABLE discrepancies (
        id uuid NOT NULL,
        reconciliation_run_id uuid NOT NULL,
        kind character varying(32) NOT NULL,
        key character varying(64) NOT NULL,
        sales_amount numeric(18,2),
        billing_amount numeric(18,2),
        CONSTRAINT pk_discrepancies PRIMARY KEY (id),
        CONSTRAINT fk_discrepancies_reconciliation_runs_reconciliation_run_id FOREIGN KEY (reconciliation_run_id) REFERENCES reconciliation_runs (id) ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE UNIQUE INDEX ix_data_sources_code ON data_sources (code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_discrepancies_reconciliation_run_id ON discrepancies (reconciliation_run_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_import_batches_data_source_id_created_at ON import_batches (data_source_id, created_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_import_records_import_batch_id_key ON import_records (import_batch_id, key);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE UNIQUE INDEX ix_import_records_import_batch_id_row_number ON import_records (import_batch_id, row_number);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_incident_events_incident_id_occurred_at ON incident_events (incident_id, occurred_at);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_incidents_source_id ON incidents (source_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_incidents_status_assigned_to ON incidents (status, assigned_to);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_reconciliation_runs_billing_batch_id ON reconciliation_runs (billing_batch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_reconciliation_runs_sales_batch_id ON reconciliation_runs (sales_batch_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_validation_issues_import_batch_id_rule_code ON validation_issues (import_batch_id, rule_code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE INDEX ix_validation_issues_import_record_id ON validation_issues (import_record_id);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    CREATE UNIQUE INDEX ix_validation_rules_data_source_id_code ON validation_rules (data_source_id, code);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261217174749_InitialSchema') THEN
    INSERT INTO "__EFMigrationsHistory" (migration_id, product_version)
    VALUES ('20261217174749_InitialSchema', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218163137_AddReconciliationCounters') THEN
    ALTER TABLE reconciliation_runs ADD excluded_orders integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218163137_AddReconciliationCounters') THEN
    ALTER TABLE reconciliation_runs ADD matched_orders integer NOT NULL DEFAULT 0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218163137_AddReconciliationCounters') THEN
    INSERT INTO "__EFMigrationsHistory" (migration_id, product_version)
    VALUES ('20261218163137_AddReconciliationCounters', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218174648_AddIncidentPriority') THEN
    ALTER TABLE incidents ADD priority character varying(32) NOT NULL DEFAULT 'Medium';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218174648_AddIncidentPriority') THEN
    ALTER TABLE incidents ADD reference character varying(64) NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218174648_AddIncidentPriority') THEN
    CREATE UNIQUE INDEX ix_incidents_rule_code_reference ON incidents (rule_code, reference) WHERE status IN ('Open', 'InReview') AND rule_code IN ('C2', 'C3', 'C4');
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261218174648_AddIncidentPriority') THEN
    INSERT INTO "__EFMigrationsHistory" (migration_id, product_version)
    VALUES ('20261218174648_AddIncidentPriority', '10.0.16');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261219160703_AddIncidentSearch') THEN
    CREATE EXTENSION IF NOT EXISTS pg_trgm;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261219160703_AddIncidentSearch') THEN
    CREATE INDEX ix_incidents_title ON incidents USING gin (title gin_trgm_ops);
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "migration_id" = '20261219160703_AddIncidentSearch') THEN
    INSERT INTO "__EFMigrationsHistory" (migration_id, product_version)
    VALUES ('20261219160703_AddIncidentSearch', '10.0.16');
    END IF;
END $EF$;
COMMIT;

