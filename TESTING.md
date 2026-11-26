# AutoDrive manual acceptance tests

These are test instructions, not executed test results. Run them on a fresh demo database on Windows.

| ID | Scenario | Expected result |
| --- | --- | --- |
| AUTH-01 | Login with admin / Admin@123 | Dashboard appears; employee, reports and audit screens visible. |
| AUTH-02 | Login with incorrect password | Error shown; dashboard does not open. |
| AUTH-03 | Login as employee / Employee@123 | Employee management, reports and audit screens hidden; vehicle editing disabled. |
| AUTH-04 | Change own password, sign out, sign in again | Old password rejected, new password accepted. |
| VEH-01 | Add a vehicle with unique registration and rate 1000 | Vehicle appears as Available. |
| VEH-02 | Add duplicate registration | Rejected. |
| VEH-03 | Enter negative rate or invalid year | Rejected. |
| CUS-01 | Add valid customer and licence | Customer appears. |
| CUS-02 | Enter duplicate licence or malformed email | Rejected. |
| RENT-01 | Rent the 1000/day vehicle to customer; due in 3 days | Base charge BDT 3000; vehicle Rented. |
| RENT-02 | Start another rental | Previously rented vehicle absent from available choices. |
| RENT-03 | Enter due date before today | Rejected. |
| PAY-01 | Record BDT 1000 against RENT-01 | Balance becomes BDT 2000. |
| PAY-02 | Pay more than outstanding amount | Rejected. |
| PAY-03 | Export receipt | Text file contains rental, vehicle, customer, payment and balance. |
| RET-01 | Return RENT-01 before due date with damage fee 500 | Late fee zero; balance BDT 2500; vehicle Available. |
| RET-02 | Try returning same rental again | Rejected or absent from active rentals. |
| RET-03 | Return an overdue rental (use test data or wait until overdue) | Daily rate multiplied by overdue calendar days. |
| MNT-01 | Start maintenance on available vehicle | Status Maintenance; vehicle unavailable for rental. |
| MNT-02 | Complete maintenance with positive cost | Status Available; cost saved. |
| EMP-01 | Add employee, disable employee, try login | Disabled account rejected. |
| REP-01 | View daily/monthly/yearly reports | Totals match payment records, grouped correctly. |
| REP-02 | Export report CSV | File opens with headers and payment totals. |
| DATA-01 | Close and reopen app | All saved records persist. |
| DATA-02 | Delete vehicle/customer with rental history | Rejected. |
| UI-01 | Search across displayed records | Matching rows only, clearing search restores table. |

For a separate SQL Server smoke test, configure a new LocalDB database using the README instructions and repeat the main workflow. Do not use production data.
