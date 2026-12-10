using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace NextGenMinds.Api.Shared.Tenancy;

public static class TenantModelBuilderExtensions
{
    /// <summary>
    /// Adds a global query filter (FamilyId == current family) to every entity that implements <see cref="ITenantOwned"/>.
    /// With nobody signed in the filter matches nothing.
    /// </summary>
    public static ModelBuilder ApplyTenantQueryFilters<TContext>(this ModelBuilder modelBuilder, TContext context)
        where TContext : DbContext, ITenantScope
    {
        var rootTenantTypes = modelBuilder.Model.GetEntityTypes()
            .Where(type => type.BaseType is null && typeof(ITenantOwned).IsAssignableFrom(type.ClrType))
            .Select(type => type.ClrType)
            .ToList();

        foreach (var clrType in rootTenantTypes)
        {
            var entity = Expression.Parameter(clrType, "e");
            var entityFamily = Expression.Convert(
                Expression.Property(entity, nameof(ITenantOwned.FamilyId)),
                typeof(Guid?));
            var currentFamily = Expression.Property(
                Expression.Constant(context, typeof(TContext)),
                nameof(ITenantScope.CurrentFamilyId));
            var filter = Expression.Lambda(Expression.Equal(entityFamily, currentFamily), entity);

            modelBuilder.Entity(clrType).HasQueryFilter(filter);
        }

        return modelBuilder;
    }
}
