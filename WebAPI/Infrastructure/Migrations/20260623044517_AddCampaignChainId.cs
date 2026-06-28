using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignChainId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Donations_TxHash_LogIndex",
                table: "Donations");

            migrationBuilder.DropIndex(
                name: "IX_Campaigns_OnChainAddress",
                table: "Campaigns");

            migrationBuilder.AddColumn<int>(
                name: "ChainId",
                table: "Campaigns",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Donations_CampaignId_TxHash_LogIndex",
                table: "Donations",
                columns: new[] { "CampaignId", "TxHash", "LogIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_ChainId_OnChainAddress",
                table: "Campaigns",
                columns: new[] { "ChainId", "OnChainAddress" },
                unique: true,
                filter: "[OnChainAddress] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Donations_CampaignId_TxHash_LogIndex",
                table: "Donations");

            migrationBuilder.DropIndex(
                name: "IX_Campaigns_ChainId_OnChainAddress",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "ChainId",
                table: "Campaigns");

            migrationBuilder.CreateIndex(
                name: "IX_Donations_TxHash_LogIndex",
                table: "Donations",
                columns: new[] { "TxHash", "LogIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_OnChainAddress",
                table: "Campaigns",
                column: "OnChainAddress",
                unique: true,
                filter: "[OnChainAddress] IS NOT NULL");
        }
    }
}
