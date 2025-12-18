using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Restaurant.Migrations
{
    /// <inheritdoc />
    public partial class AddToonOpHomepageToReservatie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_SentEmails",
                table: "SentEmails");

            migrationBuilder.RenameTable(
                name: "SentEmails",
                newName: "SentEmail");

            migrationBuilder.RenameColumn(
                name: "Subject",
                table: "SentEmail",
                newName: "Ontvanger");

            migrationBuilder.RenameColumn(
                name: "SentDate",
                table: "SentEmail",
                newName: "VerzendDatum");

            migrationBuilder.RenameColumn(
                name: "Recipient",
                table: "SentEmail",
                newName: "Onderwerp");

            migrationBuilder.AddColumn<bool>(
                name: "ToonOpHomepage",
                table: "Reservatie",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddPrimaryKey(
                name: "PK_SentEmail",
                table: "SentEmail",
                column: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_SentEmail",
                table: "SentEmail");

            migrationBuilder.DropColumn(
                name: "ToonOpHomepage",
                table: "Reservatie");

            migrationBuilder.RenameTable(
                name: "SentEmail",
                newName: "SentEmails");

            migrationBuilder.RenameColumn(
                name: "VerzendDatum",
                table: "SentEmails",
                newName: "SentDate");

            migrationBuilder.RenameColumn(
                name: "Ontvanger",
                table: "SentEmails",
                newName: "Subject");

            migrationBuilder.RenameColumn(
                name: "Onderwerp",
                table: "SentEmails",
                newName: "Recipient");

            migrationBuilder.AddPrimaryKey(
                name: "PK_SentEmails",
                table: "SentEmails",
                column: "Id");
        }
    }
}
