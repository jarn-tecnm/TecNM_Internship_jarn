using System.Linq.Expressions;

namespace TecNM.Research.Common;

// Los nombres de columna se resuelven contra la respuesta del endpoint, sin SQL dinámico.
internal static class ListOrdering
{
    private static readonly string[] Codes = ["Code", "ReferenceCode", "StudentNumber", "ApplicationNumber", "ReferenceNumber"];
    private static readonly string[] Names = ["Name", "Label", "UserName", "ResearcherName", "Title", "DegreeTitle", "PositionTitle", "OriginalFileName", "OrganizationName", "ResearchLineName", "AcademicGroupName", "Description"];

    public static IQueryable<T> Apply<T>(IQueryable<T> query, PageQuery page) =>
        Apply(query, page, (Expression<Func<T, T>>)(row => row));

    public static IQueryable<T> Apply<T, TResponse>(IQueryable<T> query, PageQuery page, Expression<Func<T, TResponse>> projection)
    {
        var parameter = projection.Parameters[0];
        var fields = Fields(projection.Body, parameter);
        var entityFields = Fields(parameter, parameter);
        Expression? Locate(IEnumerable<string> names) =>
            names.Select(name => fields.GetValueOrDefault(name) ?? entityFields.GetValueOrDefault(name))
                .FirstOrDefault(value => value is not null && IsScalar(value.Type));

        var sort = page.SortBy;
        IOrderedQueryable<T>? ordered = null;
        if (!string.IsNullOrEmpty(sort))
        {
            if (!fields.TryGetValue(sort, out var value) || !IsScalar(value.Type))
                throw new ApiFault(422, "La columna requiere ordenamiento en la vista.");
            ordered = Add(query, ordered, parameter, value, page.SortDescending);
        }

        var order = Locate(["DisplayOrder"]);
        var code = Locate(Codes);
        var name = Locate(Names);
        var familyName = Locate(["FamilyName"]);
        var givenName = Locate(["GivenName"]);
        if (familyName?.Type == typeof(string) && givenName?.Type == typeof(string))
        {
            var concat = typeof(string).GetMethod(nameof(string.Concat), [typeof(string), typeof(string), typeof(string)])!;
            name = Expression.Call(concat, familyName, Expression.Constant(" "), givenName);
        }

        // Las bandejas e historiales con un orden propio lo conservan si carecen de campos de presentación.
        if (ordered is null && order is null && code is null && name is null)
            return query;

        foreach (var key in new[] { order, code, name, Locate(["Id", "ProjectId", "AssignmentId", "SubmissionId", "OutputId"]) })
            if (key is not null)
                ordered = Add(query, ordered, parameter, key.Type == typeof(string)
                    ? Expression.Call(key, nameof(string.ToUpper), Type.EmptyTypes)
                    : key, false);
        return ordered ?? query;
    }

    private static Dictionary<string, Expression> Fields(Expression body, ParameterExpression parameter)
    {
        var fields = new Dictionary<string, Expression>(StringComparer.OrdinalIgnoreCase);
        if (body is MemberInitExpression initializer)
        {
            foreach (var member in initializer.Bindings.OfType<MemberAssignment>())
                fields.Add(member.Member.Name, member.Expression);
            body = initializer.NewExpression;
        }
        if (body is NewExpression constructor && constructor.Constructor is not null)
        {
            var names = constructor.Constructor.GetParameters();
            for (var i = 0; i < names.Length; i++)
                fields.TryAdd(constructor.Members?[i].Name ?? names[i].Name!, constructor.Arguments[i]);
        }
        if (body == parameter)
            foreach (var property in parameter.Type.GetProperties().Where(p => IsScalar(p.PropertyType)))
                fields.TryAdd(property.Name, Expression.Property(parameter, property));
        return fields;
    }

    private static bool IsScalar(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ||
            type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) ||
            type == typeof(TimeOnly) || type == typeof(Guid);
    }

    private static IOrderedQueryable<T> Add<T>(IQueryable<T> query, IOrderedQueryable<T>? ordered,
        ParameterExpression parameter, Expression key, bool descending)
    {
        var method = ordered is null
            ? descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy)
            : descending ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy);
        var source = ordered ?? query;
        var call = Expression.Call(typeof(Queryable), method, [typeof(T), key.Type],
            source.Expression, Expression.Quote(Expression.Lambda(key, parameter)));
        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(call);
    }
}
