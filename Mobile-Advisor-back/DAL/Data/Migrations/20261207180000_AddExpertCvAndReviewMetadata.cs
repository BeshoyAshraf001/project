using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Data.Migrations;

/// <inheritdoc />
public partial class _20261207180000_AddExpertCvAndReviewMetadata : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CvContentType",
            table: "ExpertProfiles",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CvFileName",
            table: "ExpertProfiles",
            type: "nvarchar(260)",
            maxLength: 260,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "CvSizeBytes",
            table: "ExpertProfiles",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CvStoragePath",
            table: "ExpertProfiles",
            type: "nvarchar(1024)",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "CvUploadedAt",
            table: "ExpertProfiles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "RejectionReason",
            table: "ExpertProfiles",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ReviewedAt",
            table: "ExpertProfiles",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ReviewedByAdminId",
            table: "ExpertProfiles",
            type: "nvarchar(450)",
            maxLength: 450,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CvContentType",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "CvFileName",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "CvSizeBytes",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "CvStoragePath",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "CvUploadedAt",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "RejectionReason",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ReviewedAt",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ReviewedByAdminId",
            table: "ExpertProfiles");
    }
}
