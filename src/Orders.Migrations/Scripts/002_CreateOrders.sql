CREATE TABLE [orders].[Orders]
(
    [Id] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_Orders_Id] DEFAULT NEWSEQUENTIALID(),
    [CustomerId] NVARCHAR(256) NOT NULL,
    [Status] VARCHAR(16) NOT NULL CONSTRAINT [DF_Orders_Status] DEFAULT 'Created',
    [CreatedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_Orders_CreatedAtUtc] DEFAULT TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'),
    [CompletedAtUtc] DATETIMEOFFSET(7) NULL,
    [RejectionReason] NVARCHAR(512) NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
);

CREATE TABLE [orders].[OrderLines]
(
    [OrderId] UNIQUEIDENTIFIER NOT NULL,
    [Sku] NVARCHAR(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [Quantity] INT NOT NULL,
    CONSTRAINT [PK_OrderLines] PRIMARY KEY ([OrderId], [Sku]),
    CONSTRAINT [FK_OrderLines_Orders] FOREIGN KEY ([OrderId]) REFERENCES [orders].[Orders] ([Id])
);

CREATE TABLE [orders].[ProcessedEvents]
(
    [EventId] NVARCHAR(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
    [ProcessedAtUtc] DATETIMEOFFSET(7) NOT NULL CONSTRAINT [DF_Orders_ProcessedEvents_ProcessedAtUtc] DEFAULT TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00'),
    CONSTRAINT [PK_Orders_ProcessedEvents] PRIMARY KEY ([EventId])
);
