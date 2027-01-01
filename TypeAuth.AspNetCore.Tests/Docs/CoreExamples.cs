using MyShop;
using ShiftSoftware.TypeAuth.Core;
using ShiftSoftware.TypeAuth.Core.Actions;
using ShiftSoftware.TypeAuth.Core.Linq;

namespace ShiftSoftware.TypeAuth.AspNetCore.Tests.Docs;

/// <summary>
/// The C# examples of TypeAuth.Docs. The pages show the lines between the "--8&lt;--" marks, and the asserts check what the
/// pages say about them.
/// </summary>
public class CoreExamples
{
    [Fact]
    public void QuickStart()
    {
        // --8<-- [start:quick-start]
        // 1. What this user can do. It usually comes from a database or from the user's token.
        var accessTree = """
            {
              "ShopActions": {
                "Invoices": ["r", "w"],
                "MaxDiscount": 10
              }
            }
            """;

        // 2. Join it with the action trees of your app.
        var typeAuth = new TypeAuthContextBuilder()
            .AddActionTree<ShopActions>()
            .AddAccessTree(accessTree)
            .Build();

        // 3. Ask.
        bool canSave = typeAuth.CanWrite(ShopActions.Invoices);        // true
        bool canDelete = typeAuth.CanDelete(ShopActions.Invoices);     // false
        bool canSeeReports = typeAuth.CanRead(ShopActions.Reports);    // false, it is not in the access tree
        decimal? discount = typeAuth.AccessValue(ShopActions.MaxDiscount);   // 10
        // --8<-- [end:quick-start]

        Assert.True(canSave);
        Assert.False(canDelete);
        Assert.False(canSeeReports);
        Assert.Equal(10, discount);
    }

    [Fact]
    public void EveryActionType()
    {
        var typeAuth = Context("""
            {
              "ShopActions": {
                "Reports": ["r"],
                "Orders": ["r", "w"],
                "Invoices": ["r", "w"],
                "SeeCostPrice": ["m"],
                "MaxDiscount": 10,
                "WorkingHours": "08:00-16:00"
              }
            }
            """);

        // --8<-- [start:types]
        typeAuth.CanRead(ShopActions.Reports);             // true
        typeAuth.CanWrite(ShopActions.Orders);             // true
        typeAuth.CanDelete(ShopActions.Invoices);          // false
        typeAuth.CanAccess(ShopActions.SeeCostPrice);      // true
        typeAuth.AccessValue(ShopActions.MaxDiscount);     // 10 (a decimal)
        typeAuth.AccessValue(ShopActions.WorkingHours);    // "08:00-16:00" (a string)
        // --8<-- [end:types]

        Assert.True(typeAuth.CanRead(ShopActions.Reports));
        Assert.True(typeAuth.CanWrite(ShopActions.Orders));
        Assert.False(typeAuth.CanDelete(ShopActions.Invoices));
        Assert.True(typeAuth.CanAccess(ShopActions.SeeCostPrice));
        Assert.Equal(10, typeAuth.AccessValue(ShopActions.MaxDiscount));
        Assert.Equal("08:00-16:00", typeAuth.AccessValue(ShopActions.WorkingHours));

        // --8<-- [start:can]
        typeAuth.Can(ShopActions.Invoices, Access.Write);          // the same as CanWrite(ShopActions.Invoices)
        typeAuth.Can(ShopActions.SeeCostPrice, Access.Maximum);    // the same as CanAccess(ShopActions.SeeCostPrice)
        // --8<-- [end:can]

        Assert.True(typeAuth.Can(ShopActions.Invoices, Access.Write));
        Assert.True(typeAuth.Can(ShopActions.SeeCostPrice, Access.Maximum));
    }

    [Theory]
    [InlineData("""{ "ShopActions": { "Invoices": ["r", "w"] } }""")]
    [InlineData("""{ "ShopActions": { "Invoices": [1, 2] } }""")]
    [InlineData("""{ "ShopActions": { "Invoices": ["Read", "Write"] } }""")]
    public void AccessCanBeWrittenInThreeWays(string accessTree)
    {
        var typeAuth = Context(accessTree);

        Assert.True(typeAuth.CanRead(ShopActions.Invoices));
        Assert.True(typeAuth.CanWrite(ShopActions.Invoices));
        Assert.False(typeAuth.CanDelete(ShopActions.Invoices));
    }

    [Fact]
    public void AGroupIsGrantedAtOnce()
    {
        var group = Context("""{ "ShopActions": { "Stock": ["r", "w"] } }""");

        Assert.True(group.CanWrite(ShopActions.Stock.Counts));
        Assert.False(group.CanRead(ShopActions.Invoices));

        var readAll = Context("""{ "ShopActions": ["r"] }""");

        Assert.True(readAll.CanRead(ShopActions.Invoices));
        Assert.True(readAll.CanRead(ShopActions.Reports));
        Assert.True(readAll.CanRead(ShopActions.Stock.Counts));
        Assert.False(readAll.CanWrite(ShopActions.Invoices));
        Assert.False(readAll.CanAccess(ShopActions.SeeCostPrice));
        Assert.Equal(0, readAll.AccessValue(ShopActions.MaxDiscount));

        // The whole access tree can be one list too. It grants every registered tree.
        var everything = Context("""["r", "w", "d", "m"]""");

        Assert.True(everything.CanDelete(ShopActions.Invoices));
        Assert.True(everything.CanAccess(ShopActions.SeeCostPrice));
        Assert.Equal(100, everything.AccessValue(ShopActions.MaxDiscount));
        Assert.Equal("00:00-24:00", everything.AccessValue(ShopActions.WorkingHours));
        Assert.True(everything.CanDelete(ShopData.Warehouses, "7"));
    }

    [Fact]
    public void EachAccessStandsAlone()
    {
        var writeOnly = Context("""{ "ShopActions": { "Invoices": ["w"] } }""");

        Assert.True(writeOnly.CanWrite(ShopActions.Invoices));
        Assert.False(writeOnly.CanRead(ShopActions.Invoices));

        var maximumOnly = Context("""{ "ShopActions": ["m"] }""");

        Assert.True(maximumOnly.CanAccess(ShopActions.SeeCostPrice));
        Assert.Equal(100, maximumOnly.AccessValue(ShopActions.MaxDiscount));
        Assert.False(maximumOnly.CanRead(ShopActions.Invoices));

        var readWriteDelete = Context("""{ "ShopActions": ["r", "w", "d"] }""");

        Assert.False(readWriteDelete.CanAccess(ShopActions.SeeCostPrice));
        Assert.Equal(0, readWriteDelete.AccessValue(ShopActions.MaxDiscount));
    }

    [Fact]
    public void WhatIsNotThereIsANo()
    {
        foreach (var accessTree in new[] { "{}", "", "null", """{ "ShopActions": {} }""", """{ "ShopActions": { "Invocies": ["r"], "OldTree": ["r"] } }""" })
        {
            var typeAuth = Context(accessTree);

            Assert.False(typeAuth.CanRead(ShopActions.Invoices));
            Assert.False(typeAuth.CanAccess(ShopActions.SeeCostPrice));
            Assert.Equal(0, typeAuth.AccessValue(ShopActions.MaxDiscount));
            Assert.Null(typeAuth.AccessValue(ShopActions.WorkingHours));
            Assert.False(typeAuth.CanRead(ShopData.Warehouses, "1"));
        }

        // An action of a tree that is not registered.
        var withoutShopData = new TypeAuthContext(
            """{ "ShopData": { "Warehouses": ["r"] } }""", typeof(ShopActions));
        Assert.False(withoutShopData.CanRead(new DynamicReadAction("Not registered"), "1"));

        // Text that is not JSON.
        Assert.ThrowsAny<Newtonsoft.Json.JsonException>(() => Context("""{ "ShopActions": """));
    }

    [Fact]
    public void SeveralRoles()
    {
        // --8<-- [start:roles]
        var cashier = """
            {
              "ShopActions": {
                "Invoices": ["r"],
                "MaxDiscount": 10,
                "WorkingHours": "08:00-12:00"
              }
            }
            """;

        var shiftManager = """
            {
              "ShopActions": {
                "Invoices": ["r", "w"],
                "MaxDiscount": 25,
                "WorkingHours": "13:00-16:00"
              }
            }
            """;

        var sara = new TypeAuthContextBuilder()
            .AddActionTree<ShopActions>()
            .AddAccessTree(cashier)
            .AddAccessTree(shiftManager)
            .Build();

        sara.CanWrite(ShopActions.Invoices);           // true, one of the roles has it
        sara.AccessValue(ShopActions.MaxDiscount);     // 25, the higher number
        sara.AccessValue(ShopActions.WorkingHours);    // "08:00-12:00, 13:00-16:00", both
        // --8<-- [end:roles]

        var otherOrder = Context(shiftManager, cashier);

        foreach (var typeAuth in new[] { sara, otherOrder })
        {
            Assert.True(typeAuth.CanWrite(ShopActions.Invoices));
            Assert.Equal(25, typeAuth.AccessValue(ShopActions.MaxDiscount));
            Assert.Equal("08:00-12:00, 13:00-16:00", typeAuth.AccessValue(ShopActions.WorkingHours));
        }
    }

    [Fact]
    public void Rows()
    {
        // --8<-- [start:rows]
        var typeAuth = new TypeAuthContextBuilder()
            .AddActionTree<ShopData>()
            .AddAccessTree("""
                {
                  "ShopData": {
                    "Warehouses": {
                      "1": ["r", "w"],
                      "3": ["r"]
                    }
                  }
                }
                """)
            .Build();

        typeAuth.CanRead(ShopData.Warehouses, "1");     // true
        typeAuth.CanWrite(ShopData.Warehouses, "3");    // false, only read
        typeAuth.CanRead(ShopData.Warehouses, "2");     // false, it is not in the list
        // --8<-- [end:rows]

        Assert.True(typeAuth.CanRead(ShopData.Warehouses, "1"));
        Assert.False(typeAuth.CanWrite(ShopData.Warehouses, "3"));
        Assert.False(typeAuth.CanRead(ShopData.Warehouses, "2"));

        // --8<-- [start:row-list]
        var readable = typeAuth.GetReadableItems(ShopData.Warehouses);

        // readable.WildCard is false: not every row.
        // readable.AccessibleIds is ["1", "3"].
        // readable.HasAccessTo("3") is true.
        // --8<-- [end:row-list]

        Assert.False(readable.WildCard);
        Assert.Equal(new[] { "1", "3" }, readable.AccessibleIds);
        Assert.True(readable.HasAccessTo("3"));

        // --8<-- [start:row-lists]
        var warehouses = typeAuth.GetAccessibleItemsByAccess(ShopData.Warehouses);

        // warehouses.Read.AccessibleIds is ["1", "3"].
        // warehouses.Write.AccessibleIds is ["1"].
        // warehouses.Delete.AccessibleIds is empty.
        // --8<-- [end:row-lists]

        Assert.Equal(new[] { "1", "3" }, warehouses.Read.AccessibleIds);
        Assert.Equal(new[] { "1" }, warehouses.Write.AccessibleIds);
        Assert.Empty(warehouses.Delete.AccessibleIds);
        Assert.Same(warehouses.Write, warehouses.For(Access.Write));

        var all = Context("""{ "ShopData": { "Warehouses": ["r"] } }""");

        Assert.True(all.CanRead(ShopData.Warehouses, "2"));
        Assert.True(all.GetReadableItems(ShopData.Warehouses).WildCard);
        Assert.Empty(all.GetReadableItems(ShopData.Warehouses).AccessibleIds);
        Assert.Null(all.GetReadableItems(ShopData.Warehouses).ConvertIds(long.Parse));
    }

    [Fact]
    public void SelfAndUnassignedRows()
    {
        var self = TypeAuthContext.SelfReferenceKey;
        var unassigned = TypeAuthContext.EmptyOrNullKey;

        Assert.Equal("_shift_software_type_auth_core_self_reference", self);
        Assert.Equal("_shift_software_type_auth_core_empty_or_null", unassigned);

        var typeAuth = Context($$"""
            {
              "ShopData": {
                "Warehouses": {
                  "{{self}}": ["r", "w"],
                  "{{unassigned}}": ["r"]
                }
              }
            }
            """);

        // --8<-- [start:self]
        var myWarehouse = "5";   // from the user's own record or token

        typeAuth.CanWrite(ShopData.Warehouses, "5", myWarehouse);    // true, it is the user's own
        typeAuth.CanWrite(ShopData.Warehouses, "6", myWarehouse);    // false
        typeAuth.CanRead(ShopData.Warehouses, null);                 // true, a record without a warehouse
        // --8<-- [end:self]

        Assert.True(typeAuth.CanWrite(ShopData.Warehouses, "5", myWarehouse));
        Assert.False(typeAuth.CanWrite(ShopData.Warehouses, "5"));
        Assert.False(typeAuth.CanWrite(ShopData.Warehouses, "6", myWarehouse));
        Assert.True(typeAuth.CanRead(ShopData.Warehouses, null));
        Assert.Equal(new long?[] { 5, null }, typeAuth.GetReadableItems(ShopData.Warehouses, myWarehouse).ConvertIds(long.Parse));
    }

    private sealed record Order(int Id, long? WarehouseId, long? FromWarehouseId);

    [Fact]
    public void FilterAQuery()
    {
        var typeAuth = Context("""{ "ShopData": { "Warehouses": { "1": ["r", "w"], "3": ["r"] } } }""");
        var db = new { Orders = new List<Order> { new(1, 1, null), new(2, 2, null), new(3, 3, null), new(4, 2, 1), new(5, 1, 2), new(6, null, null) }.AsQueryable() };

        // --8<-- [start:filter]
        var readable = typeAuth.GetReadableItems(ShopData.Warehouses);

        var orders = db.Orders.WhereAccessible(readable, long.Parse, x => x.WarehouseId);
        // --8<-- [end:filter]

        Assert.Equal(new[] { 1, 3, 5 }, orders.Select(x => x.Id));

        // --8<-- [start:filter-two]
        var moves = db.Orders.WhereAccessible(
            readable, long.Parse, x => x.WarehouseId, x => x.FromWarehouseId);
        // --8<-- [end:filter-two]

        Assert.Equal(new[] { 1, 3, 4, 5 }, moves.Select(x => x.Id));

        var order = new Order(4, 2, 1);

        // --8<-- [start:filter-row]
        bool canOpen = readable.HasAccessTo(long.Parse, order.WarehouseId, order.FromWarehouseId);
        // --8<-- [end:filter-row]

        Assert.True(canOpen);

        // No rows: an empty result, not every row.
        Assert.Empty(db.Orders.WhereAccessible(Context("{}").GetReadableItems(ShopData.Warehouses), long.Parse, x => x.WarehouseId));
        // Every row: the query is not changed.
        Assert.Same(db.Orders, db.Orders.WhereAccessible(Context("""{ "ShopData": ["r"] }""").GetReadableItems(ShopData.Warehouses), long.Parse, x => x.WarehouseId));
        // The unassigned row: the records without a warehouse.
        var unassigned = Context($$"""{ "ShopData": { "Warehouses": { "{{TypeAuthContext.EmptyOrNullKey}}": ["r"] } } }""");
        Assert.Equal(new[] { 6 }, db.Orders.WhereAccessible(unassigned.GetReadableItems(ShopData.Warehouses), long.Parse, x => x.WarehouseId).Select(x => x.Id));
    }

    [Fact]
    public void ValuesForRows()
    {
        var typeAuth = Context("""{ "ShopData": { "DiscountByWarehouse": { "1": 15, "3": 5 } } }""");

        // --8<-- [start:row-value]
        decimal? inWarehouse1 = typeAuth.AccessValue(ShopData.DiscountByWarehouse, "1");    // 15
        decimal? inWarehouse2 = typeAuth.AccessValue(ShopData.DiscountByWarehouse, "2");    // 0, the minimum
        // --8<-- [end:row-value]

        Assert.Equal(15, inWarehouse1);
        Assert.Equal(0, inWarehouse2);
    }

    // --8<-- [start:rules]
    [ActionTree("Limits", "Values with their own rules")]
    public class LimitActions
    {
        static readonly string[] Levels = { "none", "low", "medium", "high" };

        // One value wins: the higher level.
        public static readonly TextAction ExportLevel = new(
            "Export level",
            TextCombine.Pick((a, b) => Array.IndexOf(Levels, a) >= Array.IndexOf(Levels, b) ? a : b),
            minimumAccess: "none",
            maximumAccess: "high");

        // A list: a folder covers itself and everything in it.
        public static readonly TextAction Folders = new(
            "Folders",
            TextCombine.List(";", (held, entry) => held == entry || entry.StartsWith(held + "/", StringComparison.Ordinal)),
            maximumAccess: "/");
    }
    // --8<-- [end:rules]

    [Fact]
    public void RulesForText()
    {
        var typeAuth = new TypeAuthContext(new List<string>
        {
            """{ "LimitActions": { "ExportLevel": "low", "Folders": "/photos" } }""",
            """{ "LimitActions": { "ExportLevel": "medium", "Folders": "/reports/2026" } }""",
        }, typeof(LimitActions));

        // --8<-- [start:covers]
        typeAuth.AccessValue(LimitActions.ExportLevel);    // "medium"
        typeAuth.AccessValue(LimitActions.Folders);        // "/photos;/reports/2026"

        typeAuth.Covers(LimitActions.ExportLevel, "low");         // true
        typeAuth.Covers(LimitActions.ExportLevel, "high");        // false
        typeAuth.Covers(LimitActions.Folders, "/photos/summer");  // true, it is in /photos
        typeAuth.Covers(LimitActions.Folders, "/reports");        // false, only /reports/2026
        // --8<-- [end:covers]

        Assert.Equal("medium", typeAuth.AccessValue(LimitActions.ExportLevel));
        Assert.Equal("/photos;/reports/2026", typeAuth.AccessValue(LimitActions.Folders));
        Assert.True(typeAuth.Covers(LimitActions.ExportLevel, "low"));
        Assert.False(typeAuth.Covers(LimitActions.ExportLevel, "high"));
        Assert.True(typeAuth.Covers(LimitActions.Folders, "/photos/summer"));
        Assert.False(typeAuth.Covers(LimitActions.Folders, "/reports"));
    }

    [Fact]
    public void CoversANumber()
    {
        var typeAuth = Context("""{ "ShopActions": { "MaxDiscount": 10 } }""");

        // --8<-- [start:covers-number]
        typeAuth.Covers(ShopActions.MaxDiscount, "7.5");    // true
        typeAuth.Covers(ShopActions.MaxDiscount, "12");     // false
        // --8<-- [end:covers-number]

        Assert.True(typeAuth.Covers(ShopActions.MaxDiscount, "7.5"));
        Assert.False(typeAuth.Covers(ShopActions.MaxDiscount, "12"));
    }

    // --8<-- [start:order-test]
    [Fact]
    public void The_order_of_the_roles_does_not_matter()
    {
        TextCombineAssert.OrderIndependent(LimitActions.ExportLevel, "low", "high", "none", null);
    }
    // --8<-- [end:order-test]

    [Fact]
    public void EditAnAccessTree()
    {
        var storedTree = """{ "ShopActions": { "Invoices": ["r"] } }""";

        // The signed-in person, who can give only what they have.
        var manager = Context("""{ "ShopActions": { "Invoices": ["r", "w"], "Reports": ["r"], "MaxDiscount": 25 }, "ShopData": { "Warehouses": ["r", "w"] } }""");

        // --8<-- [start:edit]
        var role = new TypeAuthContext(storedTree, typeof(ShopActions), typeof(ShopData));

        role.ToggleAccess(ShopActions.Invoices, Access.Write);              // on
        role.ToggleAccess(ShopData.Warehouses, Access.Read, "3");           // on, for one row
        role.SetAccessValue(ShopActions.MaxDiscount, "40", maximumValue: "25");   // 25: no more than the maximum

        string json = role.GenerateAccessTree(manager);
        // --8<-- [end:edit]

        Assert.Equal("""{"ShopActions":{"Invoices":["r","w"],"MaxDiscount":25.0},"ShopData":{"Warehouses":{"3":["r"]}}}""", json);
    }

    [Fact]
    public void NobodyGivesMoreThanTheyHave()
    {
        // --8<-- [start:reduce]
        Type[] trees = { typeof(ShopActions), typeof(ShopData) };

        // The manager who presses Save.
        var manager = new TypeAuthContext(
            """{ "ShopActions": { "Invoices": ["r", "w"], "MaxDiscount": 25 } }""", trees);

        // What the manager sends.
        var submitted = new TypeAuthContext(
            """{ "ShopActions": { "Invoices": ["r", "w", "d"], "MaxDiscount": 50 } }""", trees);

        string saved = submitted.GenerateAccessTree(manager);
        // {"ShopActions":{"Invoices":["r","w"],"MaxDiscount":25.0}}
        // --8<-- [end:reduce]

        Assert.Equal("""{"ShopActions":{"Invoices":["r","w"],"MaxDiscount":25.0}}""", saved);

        // --8<-- [start:preserve]
        // What is stored now. Somebody else gave Delete to this role.
        var stored = new TypeAuthContext(
            """{ "ShopActions": { "Invoices": ["r", "d"], "Reports": ["r"] } }""", trees);

        // The manager removes everything and saves.
        var empty = new TypeAuthContext("{}", trees);

        string kept = empty.GenerateAccessTree(manager, stored);
        // {"ShopActions":{"Invoices":["d"],"Reports":["r"]}}
        // --8<-- [end:preserve]

        Assert.Equal("""{"ShopActions":{"Invoices":["d"],"Reports":["r"]}}""", kept);

        // --8<-- [start:report]
        AccessTreeReport report = submitted.GenerateAccessTreeWithReport(manager, stored);

        if (!report.IsAsSubmitted)
        {
            foreach (var change in report.Dropped)
                Console.WriteLine($"Not saved: {change}");

            foreach (var change in report.Kept)
                Console.WriteLine($"Kept: {change}");
        }
        // --8<-- [end:report]

        Assert.False(report.IsAsSubmitted);
        Assert.Equal(new[] { "Maximum discount: Maximum allowed value is 25. You can't grant 50" }, report.Dropped.Select(x => x.ToString()));
        Assert.Equal(new[] { "Reports: Read" }, report.Kept.Select(x => x.ToString()));
    }

    [Fact]
    public void CompareTwoPeople()
    {
        Type[] trees = { typeof(ShopActions), typeof(ShopData) };
        var manager = new TypeAuthContext(
            """{ "ShopActions": { "Invoices": ["r", "w"], "MaxDiscount": 25 } }""", trees);

        // --8<-- [start:missing]
        var role = new TypeAuthContext(
            """{ "ShopActions": { "Invoices": ["r", "w", "d"], "MaxDiscount": 50 } }""", trees);

        Dictionary<ActionBase, string> beyond = manager.FindInAccessibleActionsOn(role);

        bool canAssign = beyond.Count == 0;    // false
        // beyond[ShopActions.Invoices] is "Delete".
        // beyond[ShopActions.MaxDiscount] is "Maximum allowed value is 25. You can't grant 50".
        // --8<-- [end:missing]

        Assert.False(canAssign);
        Assert.Equal(2, beyond.Count);
        Assert.Equal("Delete", beyond[ShopActions.Invoices]);
        Assert.Equal("Maximum allowed value is 25. You can't grant 50", beyond[ShopActions.MaxDiscount]);

        // --8<-- [start:equivalent]
        AccessTreeComparer.Equivalent(
            """{ "ShopActions": { "Invoices": ["r", "w"], "Reports": ["r"] } }""",
            """{ "ShopActions": { "Reports": [1], "Invoices": [2, 1] } }""");    // true
        // --8<-- [end:equivalent]

        Assert.True(AccessTreeComparer.Equivalent(
            """{ "ShopActions": { "Invoices": ["r", "w"], "Reports": ["r"] } }""",
            """{ "ShopActions": { "Reports": [1], "Invoices": [2, 1] } }"""));
    }

    // --8<-- [start:walk]
    static void Print(ActionTreeNode node, int level = 0)
    {
        foreach (var child in node.ActionTreeItems)
        {
            var type = child.Action is null ? "group" : child.Action.Type.ToString();

            Console.WriteLine($"{new string(' ', level * 2)}{child.DisplayName} ({type})");
            Print(child, level + 1);
        }
    }
    // --8<-- [end:walk]

    [Fact]
    public void WalkTheTree()
    {
        var typeAuth = Context("{}");

        Print(typeAuth.ActionTree);

        // --8<-- [start:find]
        ActionTreeNode? node = typeAuth.FindActionTreeNode("ShopActions.Stock.Counts");

        // node.DisplayName is "Stock counts", and node.Action is ShopActions.Stock.Counts.
        // --8<-- [end:find]

        Assert.Equal("Stock counts", node!.DisplayName);
        Assert.Same(ShopActions.Stock.Counts, node.Action);

        // --8<-- [start:find-type]
        ActionBase? action = ActionTreeHelper.FindDeclaredAction(typeof(ShopActions), "Invoices");
        // --8<-- [end:find-type]

        Assert.Same(ShopActions.Invoices, action);
    }

    [Fact]
    public void NamesForRows()
    {
        // --8<-- [start:expand]
        // The rows that the setup screen shows under "Cash drawers".
        ShopData.CashDrawers.Expand(
            new List<KeyValuePair<string, string>> { new("1", "Front"), new("2", "Back office") },
            addSelf: true,
            addEmptyOrNull: true);

        var typeAuth = new TypeAuthContext("{}", typeof(ShopData));
        // The node "ShopData.CashDrawers" now has the children Self, Unassigned, Front and Back office.
        // --8<-- [end:expand]

        Assert.Equal(new[] { "Self", "Unassigned", "Front", "Back office" }, typeAuth.FindActionTreeNode("ShopData.CashDrawers")!.ActionTreeItems.Select(x => x.DisplayName));

        ShopData.CashDrawers.Expand(new List<KeyValuePair<string, string>>());
    }

    /// <summary>
    /// The docs say these in the pages "Access trees" and "Give access safely".
    /// </summary>
    [Fact]
    public void SmallPrint()
    {
        // A number can be written as text too.
        Assert.Equal(10.5m, Context("""{ "ShopActions": { "MaxDiscount": "10.5" } }""").AccessValue(ShopActions.MaxDiscount));

        // An empty list on one action grants nothing. An empty list on a group cannot be read.
        Assert.False(Context("""{ "ShopActions": { "Invoices": [] } }""").CanRead(ShopActions.Invoices));
        Assert.ThrowsAny<Exception>(() => Context("""{ "ShopActions": [] }"""));

        // A list on a group is given only by somebody who has the same list on that group.
        var everyInvoiceAccess = Context("""{ "ShopActions": { "Stock": { "Counts": ["r", "w"] } } }""");
        var wholeGroup = Context("""{ "ShopActions": { "Stock": ["r", "w"] } }""");
        Assert.NotEmpty(everyInvoiceAccess.FindInAccessibleActionsOn(wholeGroup));
        Assert.Empty(wholeGroup.FindInAccessibleActionsOn(everyInvoiceAccess));

        // One access tree cannot be written from a context of several.
        Assert.Throws<InvalidOperationException>(() => Context("{}", "{}").GenerateAccessTree(wholeGroup));

        // A value above the maximum of the person who edits is locked for them.
        var role = Context("""{ "ShopActions": { "MaxDiscount": 50 } }""");
        // --8<-- [start:can-change]
        bool canChange = role.CanChangeAccessValue(ShopActions.MaxDiscount, maximumValue: "25");    // false, the role has 50
        // --8<-- [end:can-change]
        Assert.False(canChange);

        // The name on a button is the name of the action.
        Assert.Equal("ShopActions.Stock.Counts", Context("{}").FindActionTreeNode("ShopActions.Stock.Counts")!.Path);
    }

    private static TypeAuthContext Context(params string[] accessTrees) => new(accessTrees.ToList(), typeof(ShopActions), typeof(ShopData));
}
