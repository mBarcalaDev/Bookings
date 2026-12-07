using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bookings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreventConfirmedOverlaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 CREATE EXTENSION IF NOT EXISTS btree_gist;

                                 ALTER TABLE bookings
                                 ADD CONSTRAINT ex_bookings_confirmed_overlap
                                 EXCLUDE USING gist (
                                     resource_id WITH =,
                                     (tstzrange(start_at, end_at, '[)')) WITH &&
                                 )
                                 WHERE (status = 1);
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE bookings
                                 DROP CONSTRAINT ex_bookings_confirmed_overlap;
                                 """);
        }
    }
}
