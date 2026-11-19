-- #1 Switch to master so the old database can be dropped
USE master;

-- #2 Disconnect anything still using the old database
IF DB_ID('BlockStopShop') IS NOT NULL
	ALTER DATABASE BlockStopShop SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

-- #3 Delete the old database if it's already there
DROP DATABASE IF EXISTS BlockStopShop;

-- #4 Create the database
CREATE DATABASE BlockStopShop;
GO

-- #5 Switch into the new database
USE BlockStopShop;
GO

-- #6 Create the economy schema
CREATE SCHEMA economy;
GO

-- #7 Create the players table
CREATE TABLE economy.players (
	player_id	CHAR(32)		PRIMARY KEY,
	username	VARCHAR(16)		NOT NULL,
	balance		DECIMAL(10,2)	NOT NULL
);

-- #8 Create the items table
CREATE TABLE economy.items (
	item_id		INT				PRIMARY KEY,
	item_name	VARCHAR(50)		NOT NULL,
	category	VARCHAR(20)		NOT NULL
);

-- #9 Create the shops table
CREATE TABLE economy.shops (
	shop_id		INT				PRIMARY KEY,
	owner_id	CHAR(32)		NOT NULL,
	shop_name	VARCHAR(50)		NOT NULL,
	world		VARCHAR(32)		NOT NULL,

	FOREIGN KEY (owner_id) REFERENCES economy.players (player_id)
);

-- #10 Create the shop_listings table
CREATE TABLE economy.shop_listings (
	listing_id	INT				PRIMARY KEY,
	shop_id		INT				NOT NULL,
	item_id		INT				NOT NULL,
	price		DECIMAL(10,2)	NOT NULL,
	stock		INT				NOT NULL,

	FOREIGN KEY (shop_id) REFERENCES economy.shops (shop_id),
	FOREIGN KEY (item_id) REFERENCES economy.items (item_id)
);

-- #11 Create the purchases table
CREATE TABLE economy.purchases (
	purchase_id		INT				PRIMARY KEY,
	buyer_id		CHAR(32)		NOT NULL,
	shop_id			INT				NOT NULL,
	item_id			INT				NOT NULL,
	quantity		INT				NOT NULL,
	total_paid		DECIMAL(10,2)	NOT NULL,
	purchase_date	DATETIME		NOT NULL,

	FOREIGN KEY (buyer_id) REFERENCES economy.players (player_id),
	FOREIGN KEY (shop_id) REFERENCES economy.shops (shop_id),
	FOREIGN KEY (item_id) REFERENCES economy.items (item_id)
);

-- #12 Insert the players into the players table
INSERT INTO economy.players (player_id, username, balance)
VALUES
	('58721d79781a4baa9f996d16c5f6a41b', 'CreeperQueen', 250.00),
	('36809e4bb07a4a17a1206f10e69a892a', 'DiamondDave', 1200.50),
	('09e6dca43a8f4091b382043268919309', 'OakLeaf42', 75.25);

-- #13 Insert the items into the items table
INSERT INTO economy.items (item_id, item_name, category)
VALUES
	(1, 'Diamond', 'Mineral'),
	(2, 'Oak Log', 'Block'),
	(3, 'Bread', 'Food'),
	(4, 'Iron Pickaxe', 'Tool');

-- #14 Insert the shop information into the shops table
INSERT INTO economy.shops (shop_id, owner_id, shop_name, world)
VALUES
	(1, '36809e4bb07a4a17a1206f10e69a892a', 'Daves diamonds', 'world'),
	(2, '09e6dca43a8f4091b382043268919309', 'Leafy Lumber', 'world'),
	(3, '58721d79781a4baa9f996d16c5f6a41b', 'Nether Bakery', 'world_nether');

-- #15 Insert the shop listings into the shop_listings table
INSERT INTO economy.shop_listings (listing_id, shop_id, item_id, price, stock)
VALUES
	(1, 1, 1, 45.00, 32),
	(2, 2, 2, 2.50, 128),
	(3, 3, 3, 1.75, 64),
	(4, 1, 4, 30.00, 5);

-- #16 Insert the purchases into the purchases table
INSERT INTO economy.purchases (purchase_id, buyer_id, shop_id, item_id, quantity, total_paid, purchase_date)
VALUES
	(1, '58721d79781a4baa9f996d16c5f6a41b', 1, 1, 2, 90.00, '2026-11-01 14:05:00'),
	(2, '58721d79781a4baa9f996d16c5f6a41b', 2, 2, 64, 160.00, '2026-11-02 09:30:00'),
	(3, '09e6dca43a8f4091b382043268919309', 3, 3, 10, 17.50, '2026-11-02 18:45:00'),
	(4, '36809e4bb07a4a17a1206f10e69a892a', 2, 2, 16, 40.00, '2026-11-03 11:20:00');