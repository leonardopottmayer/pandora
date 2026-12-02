-- 20261202180000-create-table-fin028-budget.up.sql
-- A monthly budget per expense category and currency, kept as validity periods: each row holds from its
-- month until the next row of the same category and currency. A null amount ends the budget from that
-- month on, so past months keep showing what was budgeted then.

CREATE TABLE finances.fin028_budget (
	id uuid NOT NULL DEFAULT uuid_generate_v7(),
	user_id uuid NOT NULL,
	category_id uuid NOT NULL,
	currency CHAR(3) NOT NULL,
	starts_on DATE NOT NULL,
	amount NUMERIC(18, 2) NULL,
	created_at TIMESTAMPTZ NOT NULL DEFAULT current_timestamp,
	updated_at TIMESTAMPTZ NULL
);

ALTER TABLE finances.fin028_budget
ADD CONSTRAINT pk_fin028 PRIMARY KEY (id);

ALTER TABLE finances.fin028_budget
ADD CONSTRAINT uq_fin028_user_category_currency_starts_on UNIQUE (user_id, category_id, currency, starts_on);

ALTER TABLE finances.fin028_budget
ADD CONSTRAINT ck_fin028_amount CHECK (amount IS NULL OR amount > 0);

ALTER TABLE finances.fin028_budget
ADD CONSTRAINT ck_fin028_starts_on CHECK (EXTRACT(DAY FROM starts_on) = 1);
