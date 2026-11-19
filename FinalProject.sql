-- #1 Switch to master so the old database can be dropped
USE master;

-- #2 Delete the old database if it's already there
DROP DATABASE IF EXISTS BlockStopShop;

-- #3 Create the database
CREATE DATABASE BlockStopShop;
GO

-- #4 Switch into the new database
USE BlockStopShop;
GO

-- #5 Create the economy schema
CREATE SCHEMA economy;
GO

-- #6 Create the players table 
CREATE TABLE economy.players (
	player_id	CHAR(32)		PRIMARY KEY,
	username	VARCHAR(16)		NOT NULL,
	balance		DECIMAL(10,2)	NOT NULL
);

-- #7 Create the items table
CREATE TABLE economy.items (
	item_id		INT				PRIMARY KEY,
	item_name	VARCHAR(50)		NOT NULL,
	category	VARCHAR(20)		NOT NULL
);

-- #8 Create the shops table
CREATE TABLE economy.shops (
	shop_id		INT				PRIMARY KEY,
	owner_id	CHAR(32)		NOT NULL, 
	shop_name	VARCHAR(50)		NOT NULL,
	world		VARCHAR(32)		NOT NULL,

	FOREIGN KEY (owner_id) REFERENCES economy.players (player_id)
);

-- #9 Create the shop_listings table
CREATE TABLE economy.shop_listings (
	listing_id	INT				PRIMARY KEY,
	shop_id		INT				NOT NULL,
	item_id		INT				NOT NULL,
	price		DECIMAL(10,2)	NOT NULL,
	stock		INT				NOT NULL,

	FOREIGN KEY (shop_id) REFERENCES economy.shops (shop_id),
	FOREIGN KEY (item_id) REFERENCES economy.items (item_id)
);

-- #10 Create the purchases table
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