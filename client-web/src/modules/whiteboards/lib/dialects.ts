/** The databases a board can model, and the column types the panel suggests for each (free text is allowed). */
export const DIALECTS = ['postgresql', 'mysql', 'sqlserver', 'oracle', 'sqlite'] as const
export type Dialect = (typeof DIALECTS)[number]

export const DIALECT_TYPES: Record<Dialect, string[]> = {
  postgresql: ['bigint', 'integer', 'smallint', 'bigserial', 'serial', 'numeric(12,2)', 'real', 'double precision', 'boolean', 'varchar(255)', 'char(1)', 'text', 'uuid', 'date', 'time', 'timestamp', 'timestamptz', 'interval', 'jsonb', 'json', 'bytea', 'inet'],
  mysql: ['bigint', 'int', 'smallint', 'tinyint', 'decimal(12,2)', 'float', 'double', 'boolean', 'varchar(255)', 'char(1)', 'text', 'longtext', 'date', 'time', 'datetime', 'timestamp', 'json', 'blob', 'enum()'],
  sqlserver: ['bigint', 'int', 'smallint', 'tinyint', 'decimal(12,2)', 'float', 'bit', 'nvarchar(255)', 'varchar(255)', 'nchar(1)', 'nvarchar(max)', 'uniqueidentifier', 'date', 'time', 'datetime2', 'datetimeoffset', 'varbinary(max)'],
  oracle: ['number(19)', 'number(10)', 'number(12,2)', 'binary_double', 'varchar2(255)', 'nvarchar2(255)', 'char(1)', 'clob', 'blob', 'date', 'timestamp', 'timestamp with time zone', 'raw(16)'],
  sqlite: ['integer', 'real', 'numeric', 'text', 'blob'],
}

export const dialectOf = (value: unknown): Dialect => (DIALECTS.includes(value as Dialect) ? (value as Dialect) : 'postgresql')
