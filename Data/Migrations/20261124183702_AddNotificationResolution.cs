using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibrarieOnline.Data.Migrations
{
    public partial class AddNotificationResolution : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Orders_OrderId",
                table: "Notifications");

            migrationBuilder.AlterColumn<int>(
                name: "OrderId",
                table: "Notifications",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "IsResolved",
                table: "Notifications",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Orders_OrderId",
                table: "Notifications",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "OrderId");

            // Rezolvam alarmele vechi pentru cartile
            // care nu mai au stoc zero.
            migrationBuilder.Sql(@"
                UPDATE n
                SET n.IsResolved = 1
                FROM Notifications n
                INNER JOIN Books b
                    ON n.BookId = b.BookId
                WHERE n.Message LIKE N'Alarmă stoc:%'
                    AND b.Stock <> 0;
            ");

            // Rezolvam notificarile vechi pentru
            // precomenzile acoperite integral.
            migrationBuilder.Sql(@"
                UPDATE n
                SET n.IsResolved = 1
                FROM Notifications n
                WHERE n.Message LIKE N'%pe precomandă%'
                    AND EXISTS (
                        SELECT 1
                        FROM OrderItems oi
                        WHERE oi.OrderId = n.OrderId
                            AND oi.BookId = n.BookId
                    )
                    AND NOT EXISTS (
                        SELECT 1
                        FROM OrderItems oi
                        WHERE oi.OrderId = n.OrderId
                            AND oi.BookId = n.BookId
                            AND oi.PendingQuantity > 0
                    );
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Orders_OrderId",
                table: "Notifications");

            migrationBuilder.Sql(@"
                DELETE FROM Notifications
                WHERE OrderId IS NULL;
            ");

            migrationBuilder.DropColumn(
                name: "IsResolved",
                table: "Notifications");

            migrationBuilder.AlterColumn<int>(
                name: "OrderId",
                table: "Notifications",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Orders_OrderId",
                table: "Notifications",
                column: "OrderId",
                principalTable: "Orders",
                principalColumn: "OrderId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}