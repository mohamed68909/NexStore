using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexStore.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddProductSearchTextAndFullTextIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF NOT EXISTS (
                    SELECT 1 FROM sys.columns 
                    WHERE [name] = N'SearchText' 
                      AND [object_id] = OBJECT_ID(N'dbo.Products')
                )
                BEGIN
                    ALTER TABLE [dbo].[Products] ADD [SearchText] nvarchar(2500) NOT NULL DEFAULT N'';
                END");

            migrationBuilder.Sql(@"
                UPDATE p
                SET [SearchText] = CONCAT(
                    ISNULL(p.[Name], N''), N' ',
                    ISNULL(p.[Description], N''), N' ',
                    ISNULL(c.[Name], N''))
                FROM [dbo].[Products] AS p
                LEFT JOIN [dbo].[Categories] AS c ON c.[Id] = p.[CategoryId];");

            migrationBuilder.Sql(@"
                IF SERVERPROPERTY('IsFullTextInstalled') = 1
                BEGIN
                    EXEC(N'
                        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE [name] = N''NexStoreFullTextCatalog'')
                            CREATE FULLTEXT CATALOG [NexStoreFullTextCatalog];

                        IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE [object_id] = OBJECT_ID(N''dbo.Products''))
                            CREATE FULLTEXT INDEX ON [dbo].[Products] ([SearchText] LANGUAGE 0)
                            KEY INDEX [PK_Products]
                            ON [NexStoreFullTextCatalog]
                            WITH CHANGE_TRACKING AUTO;');
                END",
                suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF SERVERPROPERTY('IsFullTextInstalled') = 1
                BEGIN
                    EXEC(N'
                        IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE [object_id] = OBJECT_ID(N''dbo.Products''))
                            DROP FULLTEXT INDEX ON [dbo].[Products];
                        IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE [name] = N''NexStoreFullTextCatalog'')
                            DROP FULLTEXT CATALOG [NexStoreFullTextCatalog];');
                END",
                suppressTransaction: true);

            migrationBuilder.DropColumn(
                name: "SearchText",
                table: "Products");
        }
    }
}
