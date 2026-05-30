using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaxiBackend.Migrations
{
    /// <inheritdoc />
    public partial class EnsureDriverAuthColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.Drivers', 'CreatedAt') IS NULL
                BEGIN
                    ALTER TABLE dbo.Drivers
                    ADD CreatedAt datetime2 NOT NULL
                        CONSTRAINT DF_Drivers_CreatedAt DEFAULT SYSUTCDATETIME();
                END

                IF COL_LENGTH('dbo.Drivers', 'RegistrationStatus') IS NULL
                BEGIN
                    ALTER TABLE dbo.Drivers
                    ADD RegistrationStatus nvarchar(max) NOT NULL
                        CONSTRAINT DF_Drivers_RegistrationStatus DEFAULT 'Approved';
                END

                IF COL_LENGTH('dbo.Drivers', 'PasswordHash') IS NULL
                BEGIN
                    ALTER TABLE dbo.Drivers ADD PasswordHash varbinary(max) NULL;
                END

                IF COL_LENGTH('dbo.Drivers', 'PasswordSalt') IS NULL
                BEGIN
                    ALTER TABLE dbo.Drivers ADD PasswordSalt varbinary(max) NULL;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
