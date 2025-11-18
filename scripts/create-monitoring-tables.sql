-- Create API Monitoring Tables for BrandIntelle API

-- Create ApiCallLog table if it doesn't exist
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ApiCallLog' AND xtype='U')
BEGIN
    CREATE TABLE [dbo].[ApiCallLog] (
        [Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [Endpoint] nvarchar(500) NOT NULL,
        [Method] nvarchar(10) NOT NULL,
        [StatusCode] int NOT NULL,
        [ResponseTimeMs] bigint NOT NULL,
        [Timestamp] datetime2(7) NOT NULL DEFAULT GETUTCDATE(),
        [UserAgent] nvarchar(max) NULL,
        [IpAddress] nvarchar(45) NULL,
        [UserId] nvarchar(50) NULL,
        [RequestBody] nvarchar(max) NULL,
        [ResponseBody] nvarchar(max) NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [CreatedAt] datetime2(7) NOT NULL DEFAULT GETUTCDATE(),
        [CreatedBy] nvarchar(50) NULL,
        [UpdatedAt] datetime2(7) NULL,
        [UpdatedBy] nvarchar(50) NULL,
        [IsActive] bit NOT NULL DEFAULT 1
    );
    
    -- Create indexes for performance
    CREATE INDEX [IX_ApiCallLog_Timestamp] ON [dbo].[ApiCallLog] ([Timestamp]);
    CREATE INDEX [IX_ApiCallLog_Endpoint] ON [dbo].[ApiCallLog] ([Endpoint]);
    CREATE INDEX [IX_ApiCallLog_StatusCode] ON [dbo].[ApiCallLog] ([StatusCode]);
    CREATE INDEX [IX_ApiCallLog_UserId] ON [dbo].[ApiCallLog] ([UserId]);
    
    PRINT 'ApiCallLog table created successfully';
END
ELSE
BEGIN
    PRINT 'ApiCallLog table already exists';
END


PRINT 'All monitoring tables setup completed!';
