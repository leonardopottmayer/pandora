-- 20261218120000-insert-fin002-more-categories.down.sql
-- Fails if a transaction already uses one of these categories (FK): move those entries first.

DELETE FROM finances.fin002_system_category
WHERE code IN ('foreign-transaction-tax', 'statement-refinancing', 'ai-tools', 'domains', 'security-privacy',
	'bakery', 'beverages', 'electronics-accessories', 'repairs', 'watches-jewelry', 'music-streaming',
	'celebrations', 'discounts');

UPDATE finances.fin002_system_category SET display_order = 9 WHERE code = 'other-financial';
UPDATE finances.fin002_system_category SET display_order = 6 WHERE code = 'other-subscriptions';
UPDATE finances.fin002_system_category SET display_order = 5 WHERE code = 'other-food';
UPDATE finances.fin002_system_category SET display_order = 6 WHERE code = 'other-shopping';

UPDATE finances.fin002_system_category SET name = 'Streaming' WHERE code = 'streaming';
UPDATE finances.fin002_system_category SET display_order = 2 WHERE code = 'movies-shows';
UPDATE finances.fin002_system_category SET display_order = 3 WHERE code = 'games';
UPDATE finances.fin002_system_category SET display_order = 4 WHERE code = 'events-tickets';
UPDATE finances.fin002_system_category SET display_order = 5 WHERE code = 'bars-nightlife';
UPDATE finances.fin002_system_category SET display_order = 6 WHERE code = 'other-entertainment';

UPDATE finances.fin002_system_category SET display_order = 3 WHERE code = 'reimbursements';
UPDATE finances.fin002_system_category SET display_order = 4 WHERE code = 'other-misc-income';
