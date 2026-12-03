# ProcessOrders

A C# console application that reads customer orders from a JSON file, validates the data safely, applies pricing and discount rules, generates LINQ-based sales reports, and saves the report to a text file.

## Features

- Reads order data from `orders.json`.
- Safely handles missing files, malformed JSON, missing fields, invalid dates, and negative quantities or prices without crashing.
- Applies pricing rules:
  - **Bulk Quantity Discount**: 10% off any line item with a quantity of 5 or more.
  - **VIP Customer Discount**: 10% off the order subtotal for `VIP` customers.
  - **Promo / Large Order Discount**: $20 off orders of $100+ with promo code `SAVE20`, or 5% off orders of $250+.
- Uses LINQ to calculate summary totals, top customers, sales per day, and top products.
- Prints the report to the console and saves it to `report.txt`.

## How to Run

1. Open `ProcessOrders.slnx` in Visual Studio.
2. Make sure `ProcessOrders` is set as the startup project.
3. Save the files and hit Run in the IDE.
4. The application will read `orders.json`, display the report in the console window, and save `report.txt` in the output folder.

### Running the Tests

1. In Visual Studio, set `ProcessOrders.Tests` as the startup project.
2. Save the files and hit Run in the IDE to execute the automated test suite.

## Sample Files

- `ProcessOrders/orders.json`: Sample input containing both valid orders and intentionally flawed records (missing customer name, invalid date, negative item quantity, empty item list) to demonstrate safe validation.
- `report.txt`: Example generated report produced from the sample input.

## Architecture and Design

The project is split into simple, single-purpose classes:

- **Models (`Order`, `OrderItem`)**: Hold the cleaned order data, item details, and calculated totals.
- **OrderLoader**: Uses `JavaScriptSerializer` with raw DTO classes so unexpected types or bad date strings do not crash deserialization. Each order and item is validated before being added to the clean list, and skipped items are recorded as warnings.
- **OrderPricingService**: Calculates subtotals, evaluates the pricing rules, caps discounts so totals never go negative, and stores the applied rule names.
- **OrderReportService**: Uses LINQ (`GroupBy`, `Select`, `OrderByDescending`, `Sum`, `Take`) to build the summary, top customers, sales per day, and top products sections, and writes the final report to disk.
- **ProcessOrders.Tests**: A lightweight console test project with zero external dependencies that verifies pricing calculations, bad-data handling, LINQ reporting, and file output.

## Assumptions and Known Limitations

- All monetary values are assumed to be in a single currency (USD).
- Discounts (Bulk, VIP, and Promo/Tier) can stack, and total discount is capped at the order subtotal.
- Order dates are parsed using `CultureInfo.InvariantCulture` (expected format like `YYYY-MM-DD`).
- Orders with a missing ID, missing customer name, invalid date, or zero valid items are skipped rather than partially guessed.
- The built-in `JavaScriptSerializer` is used to avoid external NuGet dependencies, which assumes reasonably sized JSON files that fit comfortably in memory.
