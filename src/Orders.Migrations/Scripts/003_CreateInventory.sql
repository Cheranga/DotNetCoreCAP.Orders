CREATE TABLE [inventory].[Reservations]
(
    [OrderId] UNIQUEIDENTIFIER NOT NULL,
    [Sku] NVARCHAR(11) NOT NULL,
    [Quantity] INT NOT NULL,
    [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT [PK_Reservations] PRIMARY KEY ([OrderId], [Sku])
);

CREATE TABLE [inventory].[ProcessedEvents]
(
    [EventId] NVARCHAR(128) NOT NULL,
    [ProcessedAtUtc] DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT [PK_Inventory_ProcessedEvents] PRIMARY KEY ([EventId])
);
