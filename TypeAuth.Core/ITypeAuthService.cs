
using ShiftSoftware.TypeAuth.Core.Actions;

namespace ShiftSoftware.TypeAuth.Core;

/// <summary>
/// Service interface for evaluating permissions against an access tree. Mirrors the public API of <see cref="TypeAuthContext"/>.
/// </summary>
public interface ITypeAuthService
{
    /// <summary>
    /// Checks whether the given action has the specified access level.
    /// </summary>
    bool Can(ActionBase action, Access access);

    /// <inheritdoc cref="Can(ActionBase, Access)"/>
    /// <param name="action">The action to check.</param>
    /// <param name="access">The access level to check for.</param>
    /// <param name="Id">The data item ID for dynamic actions. When null, checks access for unassigned/ownerless items.</param>
    /// <param name="selfId">IDs that should be treated as "self" for self-reference resolution.</param>
    bool Can(ActionBase action, Access access, string? Id, params string[]? selfId);

    /// <summary>
    /// Checks whether the given action has Read access.
    /// </summary>
    bool CanRead(ReadAction action);

    /// <inheritdoc cref="CanRead(ReadAction)"/>
    bool CanRead(DynamicReadAction action, string? Id, params string[]? selfId);

    /// <inheritdoc cref="CanRead(ReadAction)"/>
    bool CanRead(ReadWriteAction action);

    /// <inheritdoc cref="CanRead(ReadAction)"/>
    bool CanRead(DynamicReadWriteAction action, string? Id, params string[]? selfId);

    /// <inheritdoc cref="CanRead(ReadAction)"/>
    bool CanRead(ReadWriteDeleteAction action);

    /// <inheritdoc cref="CanRead(ReadAction)"/>
    bool CanRead(DynamicReadWriteDeleteAction action, string? Id, params string[]? selfId);

    /// <summary>
    /// Checks whether the given action has Write access.
    /// </summary>
    bool CanWrite(ReadWriteAction action);

    /// <inheritdoc cref="CanWrite(ReadWriteAction)"/>
    bool CanWrite(DynamicReadWriteAction action, string? Id, params string[]? selfId);

    /// <inheritdoc cref="CanWrite(ReadWriteAction)"/>
    bool CanWrite(ReadWriteDeleteAction action);

    /// <inheritdoc cref="CanWrite(ReadWriteAction)"/>
    bool CanWrite(DynamicReadWriteDeleteAction action, string? Id, params string[]? selfId);

    /// <summary>
    /// Checks whether the given action has Delete access.
    /// </summary>
    bool CanDelete(ReadWriteDeleteAction action);

    /// <inheritdoc cref="CanDelete(ReadWriteDeleteAction)"/>
    bool CanDelete(DynamicReadWriteDeleteAction action, string? Id, params string[]? selfId);

    /// <summary>
    /// Checks whether the given boolean action is granted.
    /// </summary>
    bool CanAccess(BooleanAction action);

    /// <inheritdoc cref="CanAccess(BooleanAction)"/>
    bool CanAccess(DynamicBooleanAction action, string? Id, params string[]? selfId);

    /// <summary>
    /// Returns the computed text access value for the given action.
    /// </summary>
    string? AccessValue(TextAction action);

    /// <summary>
    /// Returns the computed decimal access value for the given action.
    /// </summary>
    decimal? AccessValue(DecimalAction action);

    /// <inheritdoc cref="AccessValue(TextAction)"/>
    /// <param name="action">The action to check.</param>
    /// <param name="Id">The data item ID. When null, reads the value for unassigned/ownerless items, as Can does.</param>
    /// <param name="selfId">IDs that should be treated as "self" for self-reference resolution.</param>
    string? AccessValue(DynamicTextAction action, string? Id, params string[]? selfId);

    /// <inheritdoc cref="AccessValue(DecimalAction)"/>
    /// <param name="action">The action to check.</param>
    /// <param name="Id">The data item ID. When null, reads the value for unassigned/ownerless items, as Can does.</param>
    /// <param name="selfId">IDs that should be treated as "self" for self-reference resolution.</param>
    decimal? AccessValue(DynamicDecimalAction action, string? Id, params string[]? selfId);

    /// <summary>
    /// Returns the action tree types that were registered when building this context.
    /// </summary>
    Type[] GetRegisteredActionTrees();

    /// <summary>
    /// Finds a node in the action tree by its dot-delimited <see cref="ActionTreeNode.Path"/>
    /// (e.g. "ShiftIdentityActions.Users" or "ShiftIdentityActions.DataLevelAccess.Branches").
    /// The returned node may be an action node (<see cref="ActionTreeNode.Action"/> is set) or a
    /// grouping/tree node. Returns null when no node has that path. Expanded dynamic sub-items are
    /// never matched. The lookup is independent of the granted access trees — every registered
    /// action is resolvable regardless of what the current subject can do.
    /// </summary>
    ActionTreeNode? FindActionTreeNode(string path);

    /// <summary>
    /// Returns the list of data item IDs accessible for a dynamic action, or indicates wildcard access.
    /// </summary>
    /// <param name="dynamicAction">The dynamic action to query.</param>
    /// <param name="predicate">Filter applied to each access level to determine if an item is accessible.</param>
    /// <param name="selfId">IDs that should be treated as "self" for self-reference resolution.</param>
    AccessibleItemsResult GetAccessibleItems(DynamicAction dynamicAction, Func<Access, bool> predicate, params string[]? selfId);

    /// <summary>
    /// Returns the items the user can Read for the given dynamic action.
    /// </summary>
    AccessibleItemsResult GetReadableItems(DynamicReadAction action, params string[]? selfId);

    /// <inheritdoc cref="GetReadableItems(DynamicReadAction, string[])"/>
    AccessibleItemsResult GetReadableItems(DynamicReadWriteAction action, params string[]? selfId);

    /// <inheritdoc cref="GetReadableItems(DynamicReadAction, string[])"/>
    AccessibleItemsResult GetReadableItems(DynamicReadWriteDeleteAction action, params string[]? selfId);

    /// <summary>
    /// Returns the items the user can Write for the given dynamic action.
    /// </summary>
    AccessibleItemsResult GetWritableItems(DynamicReadWriteAction action, params string[]? selfId);

    /// <inheritdoc cref="GetWritableItems(DynamicReadWriteAction, string[])"/>
    AccessibleItemsResult GetWritableItems(DynamicReadWriteDeleteAction action, params string[]? selfId);

    /// <summary>
    /// Returns the items the user can Delete for the given dynamic action.
    /// </summary>
    AccessibleItemsResult GetDeletableItems(DynamicReadWriteDeleteAction action, params string[]? selfId);

    /// <summary>
    /// Returns accessible items for all four access levels (Read, Write, Delete, Maximum) in a single traversal.
    /// More efficient than calling <see cref="GetAccessibleItems"/> four times when all four are needed.
    /// </summary>
    AccessibleItemsByAccess GetAccessibleItemsByAccess(DynamicAction dynamicAction, params string[]? selfId);
}
