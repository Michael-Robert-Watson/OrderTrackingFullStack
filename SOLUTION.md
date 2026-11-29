# Take-Home Assignment: Order Intake & Tracking (Senior .NET + Angular)

## Discussion & Approach

The project began with an initial review of the specification to prioritize the most impactful features within a strict **4-hour timebox**.

### Architecture & Iterative Workflow
My approach reflects how I typically tackle software problems: starting from a **big-picture perspective**, identifying the core architectural pillars, and establishing a clean foundation grounded in **SOLID principles** so additional features can be extended smoothly:

* **Persistence with SQLite:** I chose SQLite over an in-memory database to persist data reliably. Configuring the schema via `OnModelCreating` ensured consistent behavior and enabled quick, direct SQL verification through a SQLite UI during development.
* **Incremental Feature Expansion:**
  * I started with a simple `Customer` name field directly on the order table to get the end-to-end flow working, then refactored it into a full `Customer` entity supporting search and reuse.
  * I implemented a **Product dropdown** rather than requiring manual entry of product details on every line item.
  * Order notes and currency fields were layered onto the existing model once the core pipeline was verified.

---

## Trade-offs & Technical Decisions (4-Hour Timebox)

To stay within the 4-hour limit while demonstrating core engineering competence, I made the following deliberate trade-offs:

* **Currency Conversion:** Implemented a `1:1` conversion rate across all currencies.
* **Server-Side Totals:** Per the requirements, invoice totals are calculated strictly on the server, so client-side totals were removed from the item list while ensuring the API accepts the required models.
* **Dates in SQLite:** Because SQLite does not natively support `DateTimeOffset`, timestamps are stored using `DateTime.UtcNow`.
* **Query Limiting (`Top X`):** Customer search and recent orders return a `Top X` result set rather than full pagination, demonstrating querying capability without over-engineering for the timebox.
* **Security & Logging:** Authentication/authorization and structured logging were omitted due to the 4-hour constraint (though logging is essential for any environment beyond local development).

---

## AI Usage & Testing

* **AI Workflow:** I used **Gemini AI** to ask initial exploratory questions and scaffold the starting structure, then iteratively built out the domain logic. Later, I used **GitHub Copilot** to generate an additional test class for `CustomerService`.
* **Unit Tests:** Once the core system was working, I reviewed and refined the generated backend unit tests, adding **NSubstitute** for mocking and structuring tests around the **AAA (Arrange-Act-Assert)** pattern.
* **Testing Scope:** Given the timebox, integration tests and Angular frontend unit tests were omitted in favor of core backend test coverage.

---

## Known Behavior & UI Notes

* **Visible Idempotency Key:** The **Generate Idempotency** control is intentionally kept visible in the UI for demonstration purposes; in production, this would be generated automatically behind the scenes.
* **Customer Selection Reset:** Saving an order resets the selected customer, requiring the user to reselect a customer for subsequent orders.
* **Manual Refresh on Status Update:** Updating an order's status does not automatically refresh the **Recent Orders** list; clicking the **Refresh** button updates the view.
