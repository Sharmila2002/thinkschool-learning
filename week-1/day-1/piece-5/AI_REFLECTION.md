Claude Code helped me refactor the discount logic using the Strategy Pattern. It separated coupon and VIP discounts into individual strategies, making the code easier to extend without adding more conditions to OrderService. It also helped register the strategies through dependency injection.

However, I noticed an important issue during my review. Claude initially capped the coupon discount separately but did not cap the combined coupon and VIP discounts. For example, a coupon discount of 198 and VIP discount of 6 could produce a total discount of 204 on a subtotal of 200. I asked Claude to fix this by applying the cap after summing all strategy results. I verified the fix with unit tests.

GitHub Copilot saved time by generating test methods for negative quantity, zero quantity, and inactive products. However, its negative-quantity test initially failed because the application did not validate negative quantities. I identified this gap and added the required validation before accepting the test as complete.

At 2 AM while debugging a production issue, I would start with Claude Code because it can help me understand the related files and trace the problem. I would still review every suggested change and run tests before trusting the solution.

This exercise taught me that AI tools can save time, but understanding the code and reviewing the results are still my responsibility