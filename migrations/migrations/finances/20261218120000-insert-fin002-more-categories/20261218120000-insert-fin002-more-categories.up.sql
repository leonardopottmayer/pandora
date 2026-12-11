-- 20261218120000-insert-fin002-more-categories.up.sql
-- More specific system categories, found while sorting real card statements: foreign transaction tax and
-- statement refinancing (Financial Expenses), AI tools, domains and security & privacy
-- (Subscriptions), bakery and beverages (Food), electronics accessories, repairs and watches &
-- jewelry (Shopping), music streaming and celebrations (Entertainment), and discounts (Misc Income).
-- "Streaming" keeps its code and becomes "Video Streaming", so entries already on it stay right.
-- Each group's catch-all moves to the last slot. Inserts are idempotent via ON CONFLICT (code).

-- Financial Expenses: accounting is 8; the catch-all moves from 9 to 11.
UPDATE finances.fin002_system_category SET display_order = 11 WHERE code = 'other-financial';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('foreign-transaction-tax', 'Foreign Transaction Tax', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'financial-expenses'), 9, false, true),
	('statement-refinancing', 'Statement Refinancing', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'financial-expenses'), 10, false, true)
ON CONFLICT (code) DO NOTHING;

-- Subscriptions: hosting is 5; the catch-all moves from 6 to 9.
UPDATE finances.fin002_system_category SET display_order = 9 WHERE code = 'other-subscriptions';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('ai-tools', 'AI Tools', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'subscriptions'), 6, false, true),
	('domains', 'Domains', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'subscriptions'), 7, false, true),
	('security-privacy', 'Security & Privacy', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'subscriptions'), 8, false, true)
ON CONFLICT (code) DO NOTHING;

-- Food: coffee & snacks is 4; the catch-all moves from 5 to 7.
UPDATE finances.fin002_system_category SET display_order = 7 WHERE code = 'other-food';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('bakery', 'Bakery', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'food'), 5, false, true),
	('beverages', 'Beverages', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'food'), 6, false, true)
ON CONFLICT (code) DO NOTHING;

-- Shopping: hobbies is 5; the catch-all moves from 6 to 9.
UPDATE finances.fin002_system_category SET display_order = 9 WHERE code = 'other-shopping';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('electronics-accessories', 'Electronics Accessories', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'shopping'), 6, false, true),
	('repairs', 'Repairs', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'shopping'), 7, false, true),
	('watches-jewelry', 'Watches & Jewelry', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'shopping'), 8, false, true)
ON CONFLICT (code) DO NOTHING;

-- Entertainment: streaming (1) becomes video streaming, music streaming takes 2, the rest move one
-- down, celebrations goes before the catch-all.
UPDATE finances.fin002_system_category SET name = 'Video Streaming' WHERE code = 'streaming';
UPDATE finances.fin002_system_category SET display_order = 3 WHERE code = 'movies-shows';
UPDATE finances.fin002_system_category SET display_order = 4 WHERE code = 'games';
UPDATE finances.fin002_system_category SET display_order = 5 WHERE code = 'events-tickets';
UPDATE finances.fin002_system_category SET display_order = 6 WHERE code = 'bars-nightlife';
UPDATE finances.fin002_system_category SET display_order = 8 WHERE code = 'other-entertainment';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('music-streaming', 'Music Streaming', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'entertainment'), 2, false, true),
	('celebrations', 'Celebrations', 'expense', (SELECT id FROM finances.fin002_system_category WHERE code = 'entertainment'), 7, false, true)
ON CONFLICT (code) DO NOTHING;

-- Misc Income: discounts goes after cashback (2); reimbursements and the catch-all move one down.
UPDATE finances.fin002_system_category SET display_order = 4 WHERE code = 'reimbursements';
UPDATE finances.fin002_system_category SET display_order = 5 WHERE code = 'other-misc-income';
INSERT INTO finances.fin002_system_category (code, name, transaction_nature, parent_category_id, display_order, is_other, is_active) VALUES
	('discounts', 'Discounts', 'income', (SELECT id FROM finances.fin002_system_category WHERE code = 'misc-income'), 3, false, true)
ON CONFLICT (code) DO NOTHING;
