using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvestAdvisor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImportWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    BrokerId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrokerName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BrokerAccountNumberLabel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccountNumberLabel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    BaseCurrency = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_accounts_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "import_jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileExtension = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    FileContents = table.Column<byte[]>(type: "bytea", nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CancellationRequested = table.Column<bool>(type: "boolean", nullable: false),
                    CompletedRows = table.Column<int>(type: "integer", nullable: false),
                    TotalRows = table.Column<int>(type: "integer", nullable: true),
                    SupportedTransactionCount = table.Column<int>(type: "integer", nullable: true),
                    EarliestOperationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    LatestOperationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    TransactionsJson = table.Column<string>(type: "jsonb", nullable: true),
                    DiagnosticsJson = table.Column<string>(type: "jsonb", nullable: true),
                    ErrorCode = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PreviewExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_jobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_import_jobs_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_import_jobs_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportJobId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OperationDateUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OperationOffsetMinutes = table.Column<short>(type: "smallint", nullable: false),
                    SourceKind = table.Column<int>(type: "integer", nullable: false),
                    SourceReference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SourceObservedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    InstrumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    InstrumentType = table.Column<int>(type: "integer", nullable: true),
                    InstrumentCurrency = table.Column<int>(type: "integer", nullable: true),
                    InstrumentName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    InstrumentTicker = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: true),
                    UnitPrice = table.Column<decimal>(type: "numeric", nullable: true),
                    Fee = table.Column<decimal>(type: "numeric", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric", nullable: true),
                    Currency = table.Column<int>(type: "integer", nullable: true),
                    SourceCurrency = table.Column<int>(type: "integer", nullable: true),
                    SourceAmount = table.Column<decimal>(type: "numeric", nullable: true),
                    TargetCurrency = table.Column<int>(type: "integer", nullable: true),
                    TargetAmount = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_transactions_accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_transactions_import_jobs_ImportJobId",
                        column: x => x.ImportJobId,
                        principalTable: "import_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_accounts_OwnerUserId_IsActive",
                table: "accounts",
                columns: new[] { "OwnerUserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_AccountId",
                table: "import_jobs",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_OwnerUserId",
                table: "import_jobs",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_Status_CreatedAtUtc",
                table: "import_jobs",
                columns: new[] { "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_import_jobs_Status_PreviewExpiresAtUtc",
                table: "import_jobs",
                columns: new[] { "Status", "PreviewExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_transactions_AccountId_OperationDateUtc",
                table: "transactions",
                columns: new[] { "AccountId", "OperationDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_transactions_ImportJobId",
                table: "transactions",
                column: "ImportJobId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "transactions");

            migrationBuilder.DropTable(
                name: "import_jobs");

            migrationBuilder.DropTable(
                name: "accounts");
        }
    }
}
