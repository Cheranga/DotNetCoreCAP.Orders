CREATE TABLE [inventory].[Reservations]
(
    [OrderId] UNIQUEIDENTIFIER NOT NULL,
    [Sku] NVARCHAR(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Quantity] INT NOT NULL,
    [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_Reservations_CreatedAtUtc] DEFAULT TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'),
    CONSTRAINT [PK_Reservations] PRIMARY KEY ([OrderId], [Sku])
);

CREATE TABLE [inventory].[ProcessedEvents]
(
    [EventId] NVARCHAR(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [ProcessedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_Inventory_ProcessedEvents_ProcessedAtUtc] DEFAULT TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'),
    CONSTRAINT [PK_Inventory_ProcessedEvents] PRIMARY KEY ([EventId])
);
