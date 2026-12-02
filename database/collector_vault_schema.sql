DROP DATABASE IF EXISTS collectors_vault_db;
CREATE DATABASE collectors_vault_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE collectors_vault_db;

CREATE TABLE Customer_Details (
    Customer_ID INT NOT NULL AUTO_INCREMENT,
    Customer_Name VARCHAR(100) NOT NULL,
    Customer_Contact VARCHAR(50) NOT NULL,
    PRIMARY KEY (Customer_ID)
);

CREATE TABLE Store_Inventory (
    Jewellery_ID INT NOT NULL AUTO_INCREMENT,
    Jewellery_Name VARCHAR(150) NOT NULL,
    Jewellery_Category VARCHAR(100) NOT NULL,
    Availability_Status VARCHAR(50) NOT NULL,
    Jewellery_Price DECIMAL(14,2) NOT NULL,
    Metal_Type VARCHAR(50) NOT NULL,
    Weight DECIMAL(8,2) NOT NULL,
    PRIMARY KEY (Jewellery_ID)
);

CREATE TABLE Purchase_Order (
    Purchase_Order_ID INT NOT NULL AUTO_INCREMENT,
    Customer_ID INT NOT NULL,
    Total_Amount DECIMAL(14,2) NOT NULL DEFAULT 0.00,
    PRIMARY KEY (Purchase_Order_ID),
    CONSTRAINT fk_purchase_order_customer FOREIGN KEY (Customer_ID) REFERENCES Customer_Details(Customer_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Order_Items (
    Purchase_Order_ID INT NOT NULL,
    Jewellery_ID INT NOT NULL,
    PRIMARY KEY (Purchase_Order_ID, Jewellery_ID),
    UNIQUE KEY uq_order_items_jewellery (Jewellery_ID),
    CONSTRAINT fk_order_items_po FOREIGN KEY (Purchase_Order_ID) REFERENCES Purchase_Order(Purchase_Order_ID) ON DELETE CASCADE ON UPDATE CASCADE,
    CONSTRAINT fk_order_items_jewellery FOREIGN KEY (Jewellery_ID) REFERENCES Store_Inventory(Jewellery_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE District_Manager (
    Manager_ID INT NOT NULL AUTO_INCREMENT,
    Manager_Name VARCHAR(100) NOT NULL,
    Manager_Contact VARCHAR(50) NOT NULL,
    Assigned_Stores INT NOT NULL DEFAULT 1,
    Total_Employee INT NOT NULL DEFAULT 0,
    PRIMARY KEY (Manager_ID)
);

CREATE TABLE Floor_Manager (
    Floor_Manager_ID INT NOT NULL AUTO_INCREMENT,
    Floor_Manager_Name VARCHAR(100) NOT NULL,
    Floor_Manager_Number VARCHAR(50) NOT NULL,
    Manager_ID INT NOT NULL,
    PRIMARY KEY (Floor_Manager_ID),
    CONSTRAINT fk_floor_manager_district FOREIGN KEY (Manager_ID) REFERENCES District_Manager(Manager_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Daily_Shift_Log (
    Shift_Log_ID INT NOT NULL AUTO_INCREMENT,
    Floor_Manager_ID INT NOT NULL,
    Work_Date DATE NOT NULL,
    Work_Shift VARCHAR(30) NOT NULL,
    Employees_Working INT NOT NULL DEFAULT 0,
    Employee_PTO INT NOT NULL DEFAULT 0,
    Employee_Absent INT NOT NULL DEFAULT 0,
    Total_Sales DECIMAL(14,2) NOT NULL DEFAULT 0.00,
    PRIMARY KEY (Shift_Log_ID),
    CONSTRAINT fk_shift_log_floor_manager FOREIGN KEY (Floor_Manager_ID) REFERENCES Floor_Manager(Floor_Manager_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Employee_Details (
    Employee_ID INT NOT NULL AUTO_INCREMENT,
    Employee_Name VARCHAR(100) NOT NULL,
    Employee_Contact VARCHAR(50) NOT NULL,
    Floor_Manager_ID INT NOT NULL,
    Work_Shift VARCHAR(30) NOT NULL,
    PRIMARY KEY (Employee_ID),
    CONSTRAINT fk_employee_floor_manager FOREIGN KEY (Floor_Manager_ID) REFERENCES Floor_Manager(Floor_Manager_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Employee_Specialization (
    Employee_ID INT NOT NULL,
    Specialization VARCHAR(100) NOT NULL,
    PRIMARY KEY (Employee_ID, Specialization),
    CONSTRAINT fk_emp_spec_employee FOREIGN KEY (Employee_ID) REFERENCES Employee_Details(Employee_ID) ON DELETE CASCADE ON UPDATE CASCADE
);

CREATE TABLE Supplier (
    Supplier_ID INT NOT NULL AUTO_INCREMENT,
    Supplier_Name VARCHAR(100) NOT NULL,
    Supplier_Number VARCHAR(50) NOT NULL,
    Supplier_Relations VARCHAR(100) NOT NULL,
    PRIMARY KEY (Supplier_ID)
);

CREATE TABLE Supply_Order (
    Order_ID INT NOT NULL AUTO_INCREMENT,
    Supplier_ID INT NOT NULL,
    Product VARCHAR(255) NOT NULL,
    Delivery_Time INT NOT NULL,
    Payment VARCHAR(50) NOT NULL,
    PRIMARY KEY (Order_ID),
    CONSTRAINT fk_supply_order_supplier FOREIGN KEY (Supplier_ID) REFERENCES Supplier(Supplier_ID) ON DELETE RESTRICT ON UPDATE CASCADE
);

CREATE TABLE Vault_Security_Audit (
    Audit_ID INT NOT NULL AUTO_INCREMENT,
    Jewellery_ID INT NOT NULL,
    Event_Type VARCHAR(100) NOT NULL,
    Old_State VARCHAR(255) NOT NULL,
    New_State VARCHAR(255) NOT NULL,
    Alert_Level VARCHAR(30) NOT NULL,
    Logged_At TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (Audit_ID)
);

DELIMITER //

CREATE TRIGGER trg_lock_collector_asset
AFTER INSERT ON Order_Items
FOR EACH ROW
BEGIN
    UPDATE Store_Inventory
    SET Availability_Status = 'Allocated - Escrow Locked'
    WHERE Jewellery_ID = NEW.Jewellery_ID;

    UPDATE Purchase_Order
    SET Total_Amount = (
        SELECT COALESCE(SUM(si.Jewellery_Price), 0.00)
        FROM Order_Items oi
        INNER JOIN Store_Inventory si ON oi.Jewellery_ID = si.Jewellery_ID
        WHERE oi.Purchase_Order_ID = NEW.Purchase_Order_ID
    )
    WHERE Purchase_Order_ID = NEW.Purchase_Order_ID;
END//

CREATE TRIGGER trg_vault_tamper_audit
AFTER UPDATE ON Store_Inventory
FOR EACH ROW
BEGIN
    IF (OLD.Availability_Status <> NEW.Availability_Status)
       OR (OLD.Weight <> NEW.Weight)
       OR (OLD.Jewellery_Price <> NEW.Jewellery_Price) THEN
        INSERT INTO Vault_Security_Audit (
            Jewellery_ID,
            Event_Type,
            Old_State,
            New_State,
            Alert_Level
        )
        VALUES (
            NEW.Jewellery_ID,
            CASE
                WHEN OLD.Weight <> NEW.Weight THEN 'WEIGHT_DISCREPANCY_DETECTED'
                WHEN OLD.Availability_Status <> NEW.Availability_Status THEN 'CUSTODY_STATUS_CHANGE'
                ELSE 'VALUATION_ADJUSTMENT'
            END,
            CONCAT('Status=', OLD.Availability_Status, '; Weight=', OLD.Weight, 'g; Price=', OLD.Jewellery_Price),
            CONCAT('Status=', NEW.Availability_Status, '; Weight=', NEW.Weight, 'g; Price=', NEW.Jewellery_Price),
            CASE
                WHEN OLD.Weight <> NEW.Weight THEN 'CRITICAL - WEIGHT TAMPER'
                ELSE 'INFO - CUSTODY LOG'
            END
        );
    END IF;
END//

DELIMITER ;

CREATE VIEW v_Security_Threat_Monitor AS
SELECT
    dsl.Shift_Log_ID,
    dm.Manager_ID,
    dm.Manager_Name AS Regional_Director,
    fm.Floor_Manager_ID,
    fm.Floor_Manager_Name AS Vault_Custodian,
    fm.Floor_Manager_Number AS Custodian_Contact,
    dsl.Work_Date,
    dsl.Work_Shift,
    dsl.Employees_Working,
    dsl.Employee_PTO,
    dsl.Employee_Absent,
    dsl.Total_Sales,
    CASE
        WHEN dsl.Employee_Absent > 0 THEN 'RED - UNDERSTAFFED VAULT'
        WHEN dsl.Total_Sales > 5000000 THEN 'AMBER - HIGH VALUE MOVEMENT'
        ELSE 'GREEN - SECURE NOMINAL'
    END AS Threat_Status
FROM Daily_Shift_Log dsl
INNER JOIN Floor_Manager fm ON dsl.Floor_Manager_ID = fm.Floor_Manager_ID
INNER JOIN District_Manager dm ON fm.Manager_ID = dm.Manager_ID;

INSERT INTO Customer_Details (Customer_Name, Customer_Contact) VALUES
('Aurelia Sovereign Family Office (Geneva)', '+41-22-819-4400'),
('Vanguard Heritage Trust (New York)', '+1-212-555-0194'),
('Maharaja BKC Private Collection (Mumbai)', '+91-22-6610-8820'),
('Kensington Royal Arts Foundation (London)', '+44-20-7946-0821'),
('Fondation Lumiere Horlogerie (Zurich)', '+41-44-580-3310');

INSERT INTO Store_Inventory (Jewellery_Name, Jewellery_Category, Availability_Status, Jewellery_Price, Metal_Type, Weight) VALUES
('Burmese Pigeon-Blood Ruby Necklace', 'High-Jewelry Necklace', 'In Geneva Vault', 8450000.00, 'Platinum 950', 142.80),
('Golconda Type IIa Diamond Ring', 'Solitaire Ring', 'In Mumbai Vault', 6200000.00, 'Platinum 950', 18.45),
('Kashmir Velvet Sapphire Tiara', 'Royal Tiara', 'In London Vault', 11750000.00, '18K White Gold', 215.60),
('Muzo Imperial Emerald Choker', 'High-Jewelry Necklace', 'Private Viewing', 5300000.00, '18K Yellow Gold', 164.20),
('Argyle Fancy Vivid Pink Diamond Brooch', 'Collector Brooch', 'Armored Transit', 4850000.00, '18K Rose Gold', 34.10),
('Ceylon Padparadscha Sapphire Bracelet', 'High-Jewelry Bracelet', 'In NY Vault', 3150000.00, 'Platinum 950', 78.90),
('Paraiba Tourmaline & Diamond Parure', 'Complete Parure', 'In Geneva Vault', 7900000.00, 'Platinum 950', 196.40),
('Natural Pearl & Spinel Drop Earrings', 'Collector Earrings', 'In Mumbai Vault', 2400000.00, '18K White Gold', 26.75);

INSERT INTO Purchase_Order (Customer_ID, Total_Amount) VALUES
(1, 0.00),
(3, 0.00);

INSERT INTO Order_Items (Purchase_Order_ID, Jewellery_ID) VALUES
(1, 7),
(2, 8);

INSERT INTO District_Manager (Manager_Name, Manager_Contact, Assigned_Stores, Total_Employee) VALUES
('Henri Vaucher (Geneva FreePort)', '+41-22-901-1100', 2, 18),
('Vikramaditya Mehta (Mumbai BKC)', '+91-22-4091-2200', 2, 16),
('Eleanor Vance (London Mayfair)', '+44-20-7946-3300', 1, 12),
('Marcus Thorne (NY Fifth Ave)', '+1-212-555-4400', 2, 14);

INSERT INTO Floor_Manager (Floor_Manager_Name, Floor_Manager_Number, Manager_ID) VALUES
('Jean-Luc Moreau', '+41-22-901-1122', 1),
('Ananya Deshmukh', '+91-22-4091-2244', 2),
('Arthur Pendelton', '+44-20-7946-3366', 3),
('Claire Sterling', '+1-212-555-4488', 4);

INSERT INTO Daily_Shift_Log (Floor_Manager_ID, Work_Date, Work_Shift, Employees_Working, Employee_PTO, Employee_Absent, Total_Sales) VALUES
(1, '2026-12-01', 'Alpha Day', 9, 1, 0, 7900000.00),
(2, '2026-12-01', 'Beta Night', 6, 0, 1, 2400000.00),
(3, '2026-12-01', 'Alpha Day', 6, 0, 0, 1250000.00),
(4, '2026-12-01', 'Gamma Swing', 7, 1, 0, 3150000.00);

INSERT INTO Employee_Details (Employee_Name, Employee_Contact, Floor_Manager_ID, Work_Shift) VALUES
('Lukas Meier', '+41-79-555-0101', 1, 'Alpha Day'),
('Sophie Laurent', '+41-79-555-0102', 1, 'Alpha Day'),
('Rohan Kulkarni', '+91-98-200-0201', 2, 'Beta Night'),
('Priya Nair', '+91-98-200-0202', 2, 'Beta Night'),
('Oliver Bennett', '+44-77-009-0301', 3, 'Alpha Day'),
('Elena Rostova', '+1-917-555-0401', 4, 'Gamma Swing');

INSERT INTO Employee_Specialization (Employee_ID, Specialization) VALUES
(1, 'UL-TL30 Dual-Custody Keyholder'),
(1, 'Armed Diplomatic Escort'),
(2, 'GIA Laser Inscription Forensics'),
(3, 'XRF Non-Destructive Assaying'),
(3, 'UL-TL30 Dual-Custody Keyholder'),
(4, 'GIA Laser Inscription Forensics'),
(5, 'Armed Diplomatic Escort'),
(6, 'XRF Non-Destructive Assaying');

INSERT INTO Supplier (Supplier_Name, Supplier_Number, Supplier_Relations) VALUES
('Malca-Amit Global Armored', '+41-22-827-8800', 'Bonded Cross-Border Vault Carrier'),
('Brink''s Global Services', '+1-212-555-7700', 'Diplomatic Air & Vault Transit'),
('Antwerp Diamond Sightholder Guild', '+32-3-231-4500', 'Kimberley-Certified Rough & Cut'),
('Mogok Heritage Gemological', '+66-2-630-9900', 'Provenance & Origin Certification');

INSERT INTO Supply_Order (Supplier_ID, Product, Delivery_Time, Payment) VALUES
(1, 'Geneva FreePort to NY Fifth Ave Sealed Case #MA-904', 48, 'Escrow Wire Settled'),
(2, 'Mumbai BKC to London Mayfair Diplomatic Pouch #BG-218', 36, 'Insured Net-15'),
(3, 'Antwerp Type IIa Parcel #AD-771 (GIA Sealed)', 72, 'Letter of Credit'),
(4, 'Ruby Origin XRF & Spectroscopic Dossier #MG-302', 24, 'Wire Transfer');
