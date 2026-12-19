IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219123213_InitialHistory'
)
BEGIN
    CREATE TABLE [Predictions] (
        [Id] bigint NOT NULL IDENTITY,
        [CreatedAtUtc] datetimeoffset NOT NULL,
        [PredictedStrengthMpa] real NOT NULL,
        [Input_Cement] real NOT NULL,
        [Input_BlastFurnaceSlag] real NOT NULL,
        [Input_FlyAsh] real NOT NULL,
        [Input_Water] real NOT NULL,
        [Input_Superplasticizer] real NOT NULL,
        [Input_CoarseAggregate] real NOT NULL,
        [Input_FineAggregate] real NOT NULL,
        [Input_Age] real NOT NULL,
        CONSTRAINT [PK_Predictions] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219123213_InitialHistory'
)
BEGIN
    CREATE INDEX [IX_Predictions_CreatedAtUtc_Id] ON [Predictions] ([CreatedAtUtc] DESC, [Id] DESC);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219123213_InitialHistory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219123213_InitialHistory', N'8.0.34');
END;
GO

COMMIT;
GO
