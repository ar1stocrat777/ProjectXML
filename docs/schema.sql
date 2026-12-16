CREATE TABLE "ImportPackages" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ImportPackages" PRIMARY KEY AUTOINCREMENT,
    "FileName" TEXT NOT NULL,
    "Format" TEXT NOT NULL,
    "FileSizeBytes" INTEGER NOT NULL,
    "FileHash" TEXT NOT NULL,
    "ImportedAt" TEXT NOT NULL,
    "SourceName" TEXT NOT NULL,
    "PeriodFrom" TEXT NULL,
    "PeriodTo" TEXT NULL,
    "TotalRecords" INTEGER NOT NULL,
    "ImportedRecords" INTEGER NOT NULL,
    "RejectedRecords" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    "ErrorMessage" TEXT NULL,
    "Comment" TEXT NULL
);


CREATE TABLE "Receipts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Receipts" PRIMARY KEY AUTOINCREMENT,
    "ImportPackageId" INTEGER NOT NULL,
    "FiscalDocumentNumber" INTEGER NOT NULL,
    "FiscalSign" TEXT NOT NULL,
    "FiscalDriveNumber" TEXT NOT NULL,
    "RegistrationNumber" TEXT NOT NULL,
    "TaxpayerInn" TEXT NOT NULL,
    "TaxpayerName" TEXT NULL,
    "OperationType" TEXT NOT NULL,
    "SettlementDate" TEXT NOT NULL,
    "TotalSum" TEXT NOT NULL,
    "CashSum" TEXT NOT NULL,
    "ElectronicSum" TEXT NOT NULL,
    "VatSum" TEXT NOT NULL,
    "TaxationSystem" TEXT NULL,
    "ValidationStatus" TEXT NOT NULL,
    "ValidationMessage" TEXT NULL,
    "SourceRowNumber" INTEGER NOT NULL,
    "RowHash" TEXT NOT NULL,
    "PaymentType" TEXT NOT NULL,
    "VatRate" TEXT NULL,
    "PrepaidSum" TEXT NOT NULL,
    "CreditSum" TEXT NOT NULL,
    "ProvisionSum" TEXT NOT NULL,
    "ShiftNumber" INTEGER NULL,
    "NumberInShift" INTEGER NULL,
    "Cashier" TEXT NULL,
    "SettlementAddress" TEXT NULL,
    "SettlementPlace" TEXT NULL,
    "BuyerContact" TEXT NULL,
    CONSTRAINT "FK_Receipts_ImportPackages" FOREIGN KEY ("ImportPackageId") REFERENCES "ImportPackages" ("Id") ON DELETE CASCADE
);


CREATE TABLE "SourceRequisites" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_SourceRequisites" PRIMARY KEY AUTOINCREMENT,
    "ReceiptId" INTEGER NOT NULL,
    "OrdinalPosition" INTEGER NOT NULL,
    "FieldName" TEXT NOT NULL,
    "FieldValue" TEXT NULL,
    "DataType" TEXT NOT NULL,
    "SourceFile" TEXT NULL,
    "SourceLine" INTEGER NOT NULL,
    "IsKey" INTEGER NOT NULL,
    "Comment" TEXT NULL,
    CONSTRAINT "FK_SourceRequisites_Receipts" FOREIGN KEY ("ReceiptId") REFERENCES "Receipts" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_ImportPackages_ImportedAt" ON "ImportPackages" ("ImportedAt");


CREATE UNIQUE INDEX "UX_ImportPackages_FileHash" ON "ImportPackages" ("FileHash");


CREATE INDEX "IX_Receipts_FN_FD" ON "Receipts" ("FiscalDriveNumber", "FiscalDocumentNumber");


CREATE INDEX "IX_Receipts_ImportPackageId" ON "Receipts" ("ImportPackageId");


CREATE INDEX "IX_Receipts_RowHash" ON "Receipts" ("RowHash");


CREATE INDEX "IX_Receipts_SettlementDate" ON "Receipts" ("SettlementDate");


CREATE INDEX "IX_Receipts_TaxpayerInn" ON "Receipts" ("TaxpayerInn");


CREATE INDEX "IX_SourceRequisites_FieldName" ON "SourceRequisites" ("FieldName");


CREATE INDEX "IX_SourceRequisites_ReceiptId" ON "SourceRequisites" ("ReceiptId");


