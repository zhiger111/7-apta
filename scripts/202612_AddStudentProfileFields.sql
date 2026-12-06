BEGIN TRANSACTION;
ALTER TABLE "AspNetUsers" ADD "Specialty" TEXT NOT NULL DEFAULT '';

ALTER TABLE "AspNetUsers" ADD "PhotoPath" TEXT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261205190000_AddStudentProfileFields', '10.0.14');

COMMIT;

