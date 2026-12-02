IF SCHEMA_ID(N'orders') IS NULL
    EXEC(N'CREATE SCHEMA [orders]');

IF SCHEMA_ID(N'inventory') IS NULL
    EXEC(N'CREATE SCHEMA [inventory]');
