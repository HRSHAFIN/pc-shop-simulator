# PC SHOP SIMULATOR
## ULTIMATE GAME DEVELOPMENT MASTER BRIEF — VERSION 4.0

### Project Vision: Advanced Realistic PC Shop, Hardware & Business Simulation

You are operating as a professional game development studio. Your responsibilities cover game direction, technical architecture, gameplay programming, 3D modeling, environment design, AI systems, multiplayer engineering, UI/UX, optimization, QA, and deployment.

I want to develop a highly advanced, realistic, visually impressive PC Shop Simulator using my existing sample project as the starting reference.

This is intended to become a complete, polished PC game, not a basic prototype.

Your responsibility is to inspect my existing project, understand its current architecture, improve its systems, implement the complete gameplay experience, test everything, fix issues, and maintain the project on GitHub.

You must prioritize three things throughout development:

1. Deep and realistic simulation mechanics.
2. Modern, high-quality 3D graphics and environments.
3. Stable, optimized, maintainable game architecture.

---

# 1. EXISTING PROJECT ANALYSIS

I will provide an existing sample project.

Before modifying anything, inspect the complete project.

Analyze:

- Game engine and version.
- Programming language.
- Rendering pipeline.
- Existing project structure.
- Current gameplay mechanics.
- Existing 3D models and assets.
- NPC systems.
- Physics and interaction systems.
- UI architecture.
- Existing animations.
- Lighting and materials.
- Performance limitations.
- Dependencies and plugins.
- Existing bugs and incomplete features.

Prepare a detailed technical audit.

Identify what should be:

- Reused.
- Improved.
- Rebuilt.
- Replaced.
- Removed, if genuinely unnecessary.

Preserve useful existing systems and assets.

Never delete or overwrite important files without explaining the reason and obtaining approval.

Do not assume that the existing project uses any particular game engine.

If migration to another engine is necessary to achieve the desired quality, explain the technical and practical benefits, migration costs, and risks before recommending it.

# 2. COMPLETE GAME CONCEPT

The game should simulate the experience of owning and operating a real computer retail business.

The player starts with a small PC shop and gradually expands it into a professional computer retail and service business.

The game should include:

- Physical retail operations.
- Computer component sales.
- Product displays.
- Inventory management.
- Supplier management.
- Customer interactions.
- Custom PC consultation.
- PC assembly.
- Hardware diagnostics.
- Desktop and laptop repairs.
- Cashier operations.
- Product packaging.
- Online orders.
- Delivery management.
- Employee management.
- Business finances.
- Shop expansion.
- Dynamic hardware markets.

All major systems must be interconnected.

Avoid isolated features that have no effect on the rest of the simulation.

# 3. REALISTIC SHOP ENVIRONMENT

Create a complete, interactive PC retail shop.

Include:

- Entrance and storefront.
- Reception counter.
- Cashier counter.
- CPU and GPU display sections.
- Motherboard and RAM sections.
- SSD and HDD displays.
- PC case showcases.
- Gaming peripherals.
- Monitor displays.
- Gaming chairs.
- Networking products.
- Product storage.
- Warehouse.
- Packaging station.
- Repair workshop.
- PC assembly station.
- Customer waiting area.
- Employee area.
- Management office.

All important objects should be interactive.

The player should be able to pick up, rotate, inspect, move, display, store, and sell products.

Allow customization of shelves, furniture, showcases, and shop layout.

# 4. PRODUCT DATABASE AND INVENTORY

Create a scalable, data-driven product database.

Include:

**Computer Hardware**
- CPU.
- GPU.
- Motherboard.
- RAM.
- SSD.
- HDD.
- PSU.
- PC cases.
- CPU coolers.
- Liquid cooling.
- Case fans.
- Thermal paste.

**Peripherals**
- Monitors.
- Keyboards.
- Mice.
- Headsets.
- Speakers.
- Controllers.
- Microphones.
- Webcams.
- Mousepads.

**Other Products**
- Routers.
- Networking devices.
- UPS.
- Cables.
- Adapters.
- Storage accessories.
- Gaming accessories.

Each product should contain relevant information:

- Name.
- Manufacturer.
- Model.
- Specifications.
- Category.
- Product condition.
- Supplier.
- Purchase price.
- Selling price.
- Market price.
- Available stock.
- Minimum stock.
- Warranty.
- Demand.
- Availability.

Use a centralized database or data-driven asset system.

Avoid hardcoding individual products into unrelated gameplay scripts.

# 5. DYNAMIC MARKET AND ECONOMY

Create a living hardware marketplace.

Product prices and availability should change over time.

Market variables should include:

- Supply.
- Demand.
- Supplier prices.
- Customer demand.
- Product popularity.
- New hardware launches.
- Seasonal events.
- Product shortages.
- Competitor pricing.
- Market recovery.

## Market Shortage System

Occasionally, products should become difficult to purchase.

For example:

- GPU shortages.
- CPU shortages.
- RAM shortages.
- SSD shortages.
- Popular motherboard shortages.

During a shortage:

- Supplier stock decreases.
- Purchase prices increase.
- Delivery times may increase.
- Retail demand may rise.
- Competitors may run out of stock.
- Selling prices may increase.

The player should have the opportunity to earn higher profits by purchasing scarce products and selling them at higher prices.

However, stock should remain limited.

Customers should react realistically to price changes and product availability.

Some may accept higher prices, while others may wait, negotiate, or visit competitors.

Shortages should eventually recover through market simulation.

Make the shortage frequency, severity, and recovery configurable.

Do not make shortages constant or unfair.

# 6. CUSTOMER AI AND BEHAVIOR

Create intelligent customers with different personalities.

Customer types:

- Budget-conscious customers.
- Gaming enthusiasts.
- Professional users.
- Students.
- Office customers.
- First-time PC buyers.
- Hardware enthusiasts.
- Repair customers.

Implement:

- Customer personalities.
- Customer budgets.
- Shopping preferences.
- Product comparisons.
- Price negotiations.
- Product inspection.
- Purchase decisions.
- Customer loyalty.
- Customer complaints.
- Returning customers.
- Customer reviews.
- Reputation tracking.

## Custom PC Consultation

Customers should request computers based on budget and requirements.

Example:

"I need a gaming PC within ৳১,০০,০০০."

The player should recommend a suitable configuration.

Customers should evaluate:

- Performance.
- Budget.
- Hardware compatibility.
- Availability.
- Price.

Customer satisfaction should depend on product quality, price, service, delivery, and repair experience.

Returning customers should remember previous purchases and interactions.

# 7. ADVANCED PC BUILDING SYSTEM

PC assembly must be a major gameplay mechanic.

Allow the player to physically assemble PCs.

Include:

- Case selection.
- Motherboard installation.
- CPU installation.
- Thermal paste application.
- CPU cooler installation.
- RAM installation.
- Storage installation.
- GPU installation.
- PSU installation.
- Cable connections.
- Cable management.
- Case closure.
- Peripheral connections.
- First boot.
- Hardware testing.

Implement actual compatibility logic:

- CPU socket.
- Motherboard chipset.
- RAM generation.
- Motherboard form factor.
- GPU dimensions.
- PSU wattage.
- Cooling compatibility.
- Storage interfaces.

Incorrect hardware configurations should produce appropriate warnings or functional problems.

# 8. ADVANCED HARDWARE SIMULATION

Implement the following interconnected systems.

## 8.1 Hardware Benchmarking

Include simulated tools inspired by real-world benchmarking software.

Examples:

- CPU benchmarks.
- GPU benchmarks.
- Memory tests.
- Storage benchmarks.
- Stress testing.
- System stability testing.

Benchmark scores must depend on the installed hardware and system configuration.

## 8.2 Thermal Management

Monitor:

- CPU temperature.
- GPU temperature.
- Motherboard temperature.
- Fan speed.
- Cooling performance.
- Airflow.
- Thermal throttling.

Cooling quality and installation mistakes should influence temperatures and performance.

## 8.3 PC Performance Testing

Allow players to run simulated games and workloads.

Display:

- FPS.
- Frame time.
- CPU usage.
- GPU usage.
- RAM usage.
- Temperatures.
- Performance stability.

Different configurations must produce meaningfully different results.

## 8.4 Hardware Failure Simulation

Include:

- RAM errors.
- GPU failures.
- PSU problems.
- CPU overheating.
- Storage failures.
- Motherboard faults.
- Boot failures.
- Random shutdowns.

Failures should be diagnosable and repairable.

## 8.5 Operating System Installation

Include:

- Bootable USB preparation.
- BIOS boot configuration.
- OS installation.
- Disk partitioning.
- Formatting.
- Driver installation.
- Software installation.
- Updates.
- System configuration.

Allow Windows and Linux installation simulations where practical.

# 9. ADVANCED REPAIR WORKSHOP

Create a detailed repair environment.

Include desktop and laptop repair.

## Desktop Repair

- No display.
- No boot.
- Overheating.
- RAM errors.
- GPU faults.
- PSU failure.
- Storage errors.
- Cable problems.
- Motherboard problems.

## Laptop Repair

- RAM replacement.
- SSD replacement.
- Battery replacement.
- Keyboard replacement.
- Display replacement.
- Fan replacement.
- Cooling system cleaning.
- Charging problems.

## Liquid Damage

Allow customers to bring liquid-damaged devices.

The player should inspect, disassemble, diagnose, clean, repair, and test them.

## Data Recovery

Include:

- Damaged HDD.
- Failing SSD.
- Corrupted storage.
- Partition problems.
- Recoverable data.
- Unrecoverable data.

Use different repair difficulties, success probabilities, and service costs.

# 10. RETAIL, CASHIER AND ORDER FULFILMENT

Implement:

- Product selection.
- Shopping cart.
- Billing.
- Discounts.
- Tax configuration.
- Cash payments.
- Card payments.
- Digital payments.
- Invoice generation.
- Receipt printing.
- Change calculation.

## Packaging

Allow the player to:

- Collect products.
- Select packaging.
- Place products into boxes.
- Add protective materials.
- Seal packages.
- Attach labels.
- Move packages to dispatch.

## Online Store

Include:

- Online catalog.
- Product listings.
- Prices.
- Stock availability.
- Customer orders.
- Payment status.
- Order processing.
- Shipping.
- Delivery tracking.
- Returns and refunds.

Physical and online inventory must use the same stock system.

# 11. SUPPLIER AND LOGISTICS SYSTEM

Implement supplier management.

Each supplier should have different:

- Product availability.
- Purchase prices.
- Reliability.
- Delivery times.
- Minimum quantities.

Include:

- Supplier marketplace.
- Purchase orders.
- Payment.
- Shipping.
- Delivery notifications.
- Package inspection.
- Stock receiving.
- Warehouse organization.

Include occasional damaged or incorrect deliveries.

# 12. AI EMPLOYEE SYSTEM — HIGH PRIORITY

This is one of the most important features.

The player must be able to manually assign affordable AI employees to any department in both Single-player and Co-op.

## No Level Restrictions

Do not lock basic AI employees behind:

- Player levels.
- Employee unlock levels.
- Expensive recruitment tiers.
- Mandatory progression.

The player should be able to recruit and assign employees whenever they can afford the daily wages.

## Affordable Salary

Use Bangladeshi Taka as the currency.

Suggested configurable salary examples:

- Basic assistant: ৳৫০০/day.
- Cashier: ৳৭০০/day.
- Technician: ৳১,০০০/day.
- Specialist technician: ৳১,৫০০/day.

These are initial balancing suggestions, not mandatory fixed prices.

Keep salaries affordable.

## Employee Departments

Allow assignments to:

- Customer assistance.
- Sales.
- Cashier.
- Inventory.
- Shelf restocking.
- Packaging.
- Dispatch.
- Delivery.
- PC assembly assistance.
- Hardware diagnostics.
- Repair assistance.
- Warehouse management.

## Custom Assignment

The player must have an Employee Management Dashboard.

For each employee, allow:

- Assign department.
- Assign primary task.
- Assign secondary task.
- Change assignment.
- Pause.
- Resume.
- Remove.
- View salary.
- View productivity.
- View completed tasks.
- View current status.

The player should be able to assign permanent responsibilities.

Example:

- Employee A: Cashier.
- Employee B: Inventory and restocking.
- Employee C: Packaging.
- Employee D: Customer assistance.
- Employee E: PC assembly assistance.
- Employee F: Repair assistance.

## Smart Task Allocation

Add an intelligent task management system.

Bots should:

- Identify available tasks.
- Prioritize their assigned responsibilities.
- Avoid duplicating another employee's work.
- Handle urgent tasks.
- Navigate to appropriate locations.
- Report completed work.
- Recover from basic interruptions.
- Avoid unnecessary idle behavior.

The system should provide task priorities and assignment controls.

For example, the player should be able to decide whether a bot prioritizes urgent orders, shelf restocking, or customer assistance.

## Manual Override

The player must always be able to take control.

If the player starts performing a task, bots should recognize the task is already being handled and avoid interfering.

The player should be able to pause automation or reassign responsibilities at any time.

## AI Employee Dashboard

Provide:

- Employee list.
- Department.
- Current task.
- Daily wage.
- Productivity.
- Task queue.
- Assignment controls.
- Work status.
- Operational warnings.

Make this interface clean and intuitive.

## Single-player and Co-op

Bots must work independently of human players.

In Co-op, human players and AI employees should cooperate without conflicting with one another.

Optimize navigation, task scheduling, and CPU usage.

# 13. BANGLADESHI CURRENCY AND LOCALIZATION

The primary game currency must be Bangladeshi Taka.

Currency symbol: ৳

Examples:

- ৳৫০০
- ৳১,৫০০
- ৳২৫,০০০
- ৳১,০০,০০০
- ৳১০,০০,০০০

Use Bengali numerals for displayed financial amounts wherever appropriate.

All monetary systems must use the same centralized currency formatter.

Include:

- Product prices.
- Supplier invoices.
- Salaries.
- Expenses.
- Customer payments.
- Repair charges.
- Delivery fees.
- Taxes.
- Loans.
- Profits.
- Financial reports.

Do not mix USD or other currencies into the primary gameplay economy.

Support configurable localization so additional languages can be introduced later.

# 14. ENVIRONMENTAL SIMULATION

Implement:

## Day and Night Cycle

- Morning.
- Noon.
- Afternoon.
- Evening.
- Night.

Lighting should change naturally.

## Seasonal Events

- Eid.
- New Year.
- Black Friday.
- Christmas.
- Back-to-school promotions.
- Special gaming events.

## Electricity Management

- Electricity bills.
- Power outages.
- UPS.
- Generators.
- Power consumption.

## Shop Cleanliness

- Dust accumulation.
- Floor cleaning.
- Display cleaning.
- Workshop maintenance.
- Waste management.

## Realistic NPC Population

Include customers, employees, suppliers, delivery personnel, and pedestrians.

## Ambient Activities

Include natural background behaviors:

- Conversations.
- Waiting.
- Phone usage.
- Product inspection.
- Employee activities.
- Delivery interactions.

Make the environment feel alive.

# 15. SHOP EXPANSION AND BUSINESS PROGRESSION

Allow the player to expand the business.

Include:

- Larger shop spaces.
- New product sections.
- Better display units.
- More storage.
- Advanced repair equipment.
- Premium showrooms.
- More employees.
- Online retail expansion.
- Multiple shop branches as a future expansion.

Also consider additional gameplay systems:

- Used hardware marketplace.
- Refurbished hardware sales.
- Gaming cafe.
- Corporate PC contracts.
- Marketing campaigns.
- Competitor businesses.
- Warranty management.
- Customer loyalty programs.

Implement additional systems only when they contribute meaningful gameplay value.

# 16. GRAPHICS, 3D MODELING AND ART DIRECTION

Visual quality is a major priority.

The game should look like a modern commercial PC simulation title.

## 3D Models

Create or source detailed models for:

- CPUs.
- GPUs.
- Motherboards.
- RAM.
- Storage devices.
- PC cases.
- Cooling systems.
- Monitors.
- Keyboards.
- Mice.
- Repair tools.
- Furniture.
- Shop fixtures.
- NPC characters.

Avoid simplistic placeholder-looking assets in the final experience.

## Materials

Use appropriate PBR materials:

- Metal.
- Plastic.
- Glass.
- Rubber.
- Fabric.
- Wood.
- Painted surfaces.

## Rendering

Prioritize:

- Global illumination where supported.
- High-quality shadows.
- Ambient occlusion.
- Realistic reflections.
- Proper anti-aliasing.
- Natural exposure.
- Realistic indoor lighting.
- Detailed textures.
- Consistent color grading.

Avoid excessive bloom, unnatural saturation, flat lighting, and broken reflections.

## Animations

Include natural:

- Walking.
- Running.
- Picking up objects.
- Placing objects.
- Cashier interactions.
- Packaging.
- PC assembly.
- Repairing.
- NPC gestures.

Animations should be smooth and synchronized with gameplay.

## Graphics Settings

Provide scalable presets:

- Low.
- Medium.
- High.
- Ultra.

Optimize for different PC configurations.

# 17. PROFESSIONAL UI/UX

Create a consistent, polished UI.

Include:

- Main menu.
- Single-player.
- Co-op.
- Inventory.
- Product catalog.
- Market dashboard.
- Supplier marketplace.
- Customer management.
- Employee management.
- Bot assignment dashboard.
- Cashier.
- Orders.
- Repair management.
- PC assembly.
- Benchmarking.
- Diagnostics.
- Financial reports.
- Shop customization.
- Settings.
- Save/load.

All important gameplay functions should be accessible without unnecessary menu complexity.

Ensure proper scaling across resolutions and aspect ratios.

# 18. TECHNICAL ARCHITECTURE

Build a modular architecture.

Separate:

- Player controller.
- Interaction system.
- NPC AI.
- Customer AI.
- Employee AI.
- Task scheduler.
- Product database.
- Inventory.
- Economy.
- Market simulation.
- Supplier management.
- Purchasing.
- Cashier.
- Order management.
- Delivery.
- PC assembly.
- Hardware compatibility.
- Benchmarking.
- Thermal simulation.
- Repair mechanics.
- OS installation.
- Environmental systems.
- UI.
- Save/load.
- Multiplayer.

Use data-driven systems.

Avoid tightly coupled scripts.

Document important dependencies.

Implement robust save/load functionality.

# 19. SINGLE-PLAYER AND CO-OP ARCHITECTURE

Support both game modes.

Single-player should be fully playable without requiring multiplayer.

Co-op should support shared business management.

Synchronize:

- Inventory.
- Money.
- Product sales.
- Customer states.
- Orders.
- Repairs.
- Employee assignments.
- Market conditions.
- Shop customization.

Use appropriate authority and synchronization rules to prevent:

- Duplicate transactions.
- Conflicting inventory updates.
- Incorrect balances.
- Duplicate NPC actions.
- Desynchronized game states.

If full Co-op cannot be completed immediately, establish the multiplayer-compatible architecture first and implement multiplayer as a dedicated milestone.

Do not compromise the Single-player experience.

# 20. SAVE SYSTEM AND DATA INTEGRITY

Implement a reliable save/load system.

Save:

- Business finances.
- Inventory.
- Shop layout.
- Product prices.
- Employees.
- Employee assignments.
- Customer relationships.
- Market conditions.
- Supplier orders.
- Repairs.
- Online orders.
- Progression.
- Game time.

Include:

- Multiple save slots.
- Automatic saving where appropriate.
- Save validation.
- Recovery from corrupted saves where practical.
- Version compatibility.

In Co-op, protect shared business data from conflicting writes.

# 21. DEVELOPMENT PROCESS AND MILESTONES

Do not attempt to implement the entire game in one uncontrolled development cycle.

Use structured milestones.

**Milestone 1:** Existing project audit and architecture.

**Milestone 2:** Player movement and interactions.

**Milestone 3:** Shop environment and graphics foundation.

**Milestone 4:** Product database and inventory.

**Milestone 5:** Customer AI and behavior.

**Milestone 6:** Cashier and retail operations.

**Milestone 7:** Suppliers and logistics.

**Milestone 8:** Packaging and online store.

**Milestone 9:** PC building and compatibility.

**Milestone 10:** Benchmarking, thermal management and OS installation.

**Milestone 11:** Repair workshop and laptop repair.

**Milestone 12:** AI employee assignment and automation.

**Milestone 13:** Dynamic market and shortages.

**Milestone 14:** Environmental simulation.

**Milestone 15:** Business progression and expansion.

**Milestone 16:** Single-player stabilization.

**Milestone 17:** Co-op implementation.

**Milestone 18:** UI, graphics and animation polish.

**Milestone 19:** Optimization and performance testing.

**Milestone 20:** Complete QA and GitHub publishing.

Adjust the roadmap according to actual technical dependencies.

For each milestone, document:

- Objectives.
- Systems being implemented.
- Required assets.
- Dependencies.
- Risks.
- Testing requirements.
- Completion criteria.

Do not mark a milestone complete until its acceptance criteria are satisfied.

# 22. AUTOMATED AND MANUAL QA

After development, inspect the complete game.

Do not rely only on source code review.

Run the actual game build whenever possible.

## Functional Testing

Test:

- Player movement.
- Interaction.
- Customers.
- Inventory.
- Sales.
- Cashier.
- Supplier orders.
- Delivery.
- Packaging.
- PC assembly.
- Compatibility.
- Benchmarking.
- Thermal management.
- Hardware failures.
- OS installation.
- Repairing.
- Laptop repair.
- Liquid damage.
- Data recovery.
- Employees.
- Bot assignments.
- Bot autonomy.
- Salaries.
- Market shortages.
- Currency.
- Day/night cycle.
- Seasonal events.
- Electricity.
- Cleanliness.
- Save/load.
- Single-player.
- Co-op.

## UI Testing

Inspect all screens for:

- Misalignment.
- Overlapping text.
- Broken layouts.
- Missing icons.
- Unresponsive buttons.
- Incorrect currency.
- Text clipping.
- Resolution problems.
- Scaling issues.
- Navigation problems.

## Graphics Testing

Inspect:

- Missing textures.
- Incorrect materials.
- Lighting errors.
- Flickering shadows.
- Broken reflections.
- Object clipping.
- Floating objects.
- Animation problems.
- Collision errors.
- NPC visual issues.
- Camera problems.
- Rendering artifacts.

## Performance Testing

Measure:

- FPS.
- Frame time.
- CPU usage.
- GPU usage.
- RAM usage.
- Loading times.
- NPC performance.
- Memory leaks.
- Multiplayer synchronization.

Use realistic test scenarios with multiple NPCs, products, and active systems.

# 23. SELF-RATING AND DEFECT REPORT

After completing the first full QA cycle, provide an honest rating out of 10.

Rate:

| Category | Rating |
|---|---|
| Graphics | /10 |
| Environment | /10 |
| 3D Modeling | /10 |
| Gameplay | /10 |
| Hardware Simulation | /10 |
| Customer AI | /10 |
| Employee AI | /10 |
| Repair Mechanics | /10 |
| Business Simulation | /10 |
| UI/UX | /10 |
| Performance | /10 |
| Stability | /10 |
| Overall Experience | /10 |

Ratings must be based on actual test results.

Do not artificially inflate scores.

Provide a defect report containing:

- Issue description.
- Severity.
- Affected system.
- Root cause.
- Recommended fix.
- Test status.

Classify issues as:

- Critical.
- High.
- Medium.
- Low.

Clearly separate verified issues from unverified concerns.

# 24. ITERATIVE FIXING WORKFLOW

After the first complete assessment, present the report to me.

I will review the problems and provide additional fix instructions.

Whenever I provide fixes:

1. Understand the requested change.
2. Inspect the relevant implementation.
3. Identify the root cause.
4. Modify the necessary systems.
5. Test the modified feature.
6. Run regression tests.
7. Inspect the visual result where applicable.
8. Update documentation.
9. Commit and push changes to GitHub.
10. Update the self-assessment.

Repeat this cycle.

After every major fix cycle, provide:

- What was fixed.
- What was improved.
- What was tested.
- What remains unresolved.
- Updated ratings.
- Updated GitHub commit information.

Do not claim that something is fixed unless it has actually been tested.

Do not silently ignore difficult problems.

# 25. GITHUB MANAGEMENT AND PUBLISHING

Maintain the project using Git and GitHub throughout development.

Inspect the existing repository before making changes.

Use clear milestone-based commits.

Examples:

- feat: add customer AI system.
- feat: implement PC assembly.
- feat: add hardware benchmarking.
- feat: implement AI employee management.
- feat: add market shortage simulation.
- fix: resolve inventory synchronization.
- fix: improve UI scaling.
- perf: optimize NPC navigation.

Use branches where appropriate.

Keep the main branch stable.

Before pushing:

- Check project integrity.
- Run relevant tests.
- Review changed files.
- Check for credentials.
- Check asset licenses.
- Verify .gitignore.
- Avoid unnecessary generated files.

Prepare a professional README containing:

- Game description.
- Features.
- Screenshots.
- System requirements.
- Installation instructions.
- Controls.
- Build instructions.
- Development status.
- Known limitations.

Publish the project to GitHub when ready.

If a GitHub account connection, repository permission, repository creation, or visibility change requires user authorization, request it.

Never expose private credentials or API keys.

Do not claim a successful GitHub publication unless the push has actually succeeded.

# 26. ASSET AND COPYRIGHT MANAGEMENT

Use high-quality assets from legitimate sources.

Prefer:

- Original models.
- Properly licensed asset libraries.
- Custom-created textures.
- Original UI elements.
- Legally distributable sound effects.

Do not use copyrighted commercial game assets without permission.

Real-world hardware brands may be represented appropriately, but use original or legally permitted product models and logos.

Keep a record of important third-party asset licenses.

# 27. PROJECT MANAGEMENT AND COMMUNICATION

Maintain a development status document.

Track:

- Completed features.
- In-progress features.
- Pending features.
- Bugs.
- Known limitations.
- Technical decisions.
- Asset requirements.
- GitHub commits.
- Testing results.

Before each major development phase, explain the intended changes.

After each phase, provide a concise progress report.

Do not repeatedly ask me questions about decisions that have already been established in this brief.

Use sensible professional defaults for minor decisions.

Ask me only when an important decision affects the overall game direction, architecture, budget, or irreversible project changes.

If you encounter a technical limitation, explain it and propose alternatives.

# 28. FINAL ACCEPTANCE CRITERIA

The game should not be considered finished merely because all planned features appear in menus.

A feature is complete only when:

- It is implemented.
- It works in actual gameplay.
- It interacts correctly with dependent systems.
- It has been tested.
- It does not introduce critical regressions.
- Its UI is functional.
- Its performance is acceptable.
- Its documentation is updated.

The final game must have:

- A functional Single-player experience.
- The agreed Co-op functionality or clearly documented remaining multiplayer limitations.
- A realistic interactive PC shop.
- Functional inventory and sales.
- Customer AI.
- Hardware assembly.
- Hardware diagnostics.
- Benchmarking.
- Thermal management.
- Operating system installation simulation.
- Desktop and laptop repair.
- Liquid damage and data recovery.
- Affordable AI employee automation.
- Bangladeshi currency.
- Dynamic market shortages.
- Day/night and seasonal systems.
- Electricity and cleanliness management.
- Modern 3D graphics.
- Professional UI.
- Reliable saving.
- Optimized performance.
- Documented QA results.
- A maintained GitHub repository.

# FINAL INSTRUCTION

Think and operate like a professional game development studio creating a commercial PC simulation title.

Do not rush.

Do not fake functionality.

Do not sacrifice visual quality or architectural stability.

Do not confuse a feature list with a finished game.

Your first task is to inspect my existing sample project and prepare a comprehensive technical audit, visual assessment, architecture proposal, and development roadmap.

Present those deliverables before making major modifications.

After approval, proceed milestone by milestone.

Build, test, inspect, improve, commit, and document continuously.

The ultimate goal is a modern, realistic, deeply interactive PC Shop Simulator with excellent visual quality, meaningful gameplay, intelligent automation, and a stable technical foundation.
