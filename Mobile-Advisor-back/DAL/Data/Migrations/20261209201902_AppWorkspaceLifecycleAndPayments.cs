using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Data.Migrations;

/// <inheritdoc />
public partial class _20261209201902_AppWorkspaceLifecycleAndPayments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<string>(
            name: "TransactionReference",
            table: "Payments",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)");

        migrationBuilder.AddColumn<string>(
            name: "ProviderTransactionId",
            table: "Payments",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MediaContentType",
            table: "Messages",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MediaName",
            table: "Messages",
            type: "nvarchar(260)",
            maxLength: 260,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "MediaStoragePath",
            table: "Messages",
            type: "nvarchar(1024)",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Bio",
            table: "ExpertProfiles",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)");

        migrationBuilder.AddColumn<string>(
            name: "ApplicationAnswer",
            table: "ExpertProfiles",
            type: "nvarchar(max)",
            maxLength: 8000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "Capabilities",
            table: "ExpertProfiles",
            type: "nvarchar(4000)",
            maxLength: 4000,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "ProofContentType",
            table: "ExpertProfiles",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ProofFileName",
            table: "ExpertProfiles",
            type: "nvarchar(260)",
            maxLength: 260,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "ProofSizeBytes",
            table: "ExpertProfiles",
            type: "bigint",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ProofStoragePath",
            table: "ExpertProfiles",
            type: "nvarchar(1024)",
            maxLength: 1024,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "AskingPrice",
            table: "Consultations",
            type: "decimal(18,2)",
            precision: 18,
            scale: 2,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "PaymentExpiresAt",
            table: "Consultations",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Topic",
            table: "Consultations",
            type: "nvarchar(2000)",
            maxLength: 2000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Usage",
            table: "Consultations",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ProviderTransactionId",
            table: "Payments");

        migrationBuilder.DropColumn(
            name: "MediaContentType",
            table: "Messages");

        migrationBuilder.DropColumn(
            name: "MediaName",
            table: "Messages");

        migrationBuilder.DropColumn(
            name: "MediaStoragePath",
            table: "Messages");

        migrationBuilder.DropColumn(
            name: "ApplicationAnswer",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "Capabilities",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ProofContentType",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ProofFileName",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ProofSizeBytes",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "ProofStoragePath",
            table: "ExpertProfiles");

        migrationBuilder.DropColumn(
            name: "AskingPrice",
            table: "Consultations");

        migrationBuilder.DropColumn(
            name: "PaymentExpiresAt",
            table: "Consultations");

        migrationBuilder.DropColumn(
            name: "Topic",
            table: "Consultations");

        migrationBuilder.DropColumn(
            name: "Usage",
            table: "Consultations");

        migrationBuilder.AlterColumn<string>(
            name: "TransactionReference",
            table: "Payments",
            type: "nvarchar(max)",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(200)",
            oldMaxLength: 200);

        migrationBuilder.AlterColumn<string>(
            name: "Bio",
            table: "ExpertProfiles",
            type: "nvarchar(max)",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(4000)",
            oldMaxLength: 4000);
    }
}
