// The action trees of the examples in TypeAuth.Docs. The pages show parts of this file, so a change here changes the docs.
// After a change, export them again for the demos on the site: see TypeAuth.Docs/README.md.

// --8<-- [start:shop]
using ShiftSoftware.TypeAuth.Core;
using ShiftSoftware.TypeAuth.Core.Actions;

namespace MyShop;

[ActionTree("Shop", "What people can do in the shop")]
public class ShopActions
{
    public static readonly ReadWriteDeleteAction Invoices = new("Invoices");
    public static readonly ReadWriteAction Orders = new("Orders");
    public static readonly ReadAction Reports = new("Reports");
    public static readonly BooleanAction SeeCostPrice = new("See cost price");
    public static readonly DecimalAction MaxDiscount =
        new("Maximum discount", "In percent", 0, 100);
    public static readonly TextAction WorkingHours =
        new("Working hours", TextCombine.UnionList(", "), maximumAccess: "00:00-24:00");

    [ActionTree("Stock", "What people can do in the stock")]
    public class Stock
    {
        public static readonly ReadWriteAction Counts = new("Stock counts");
    }
}
// --8<-- [end:shop]

// --8<-- [start:data]
[ActionTree("Shop data", "Which rows people can reach")]
public class ShopData
{
    public static readonly DynamicReadWriteDeleteAction Warehouses = new("Warehouses");
    public static readonly DynamicBooleanAction CashDrawers = new("Cash drawers");
    public static readonly DynamicDecimalAction DiscountByWarehouse =
        new("Discount by warehouse", "In percent", 0, 100);
}
// --8<-- [end:data]
