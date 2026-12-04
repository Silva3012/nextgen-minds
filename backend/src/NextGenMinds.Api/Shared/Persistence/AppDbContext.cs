using Microsoft.EntityFrameworkCore;

namespace NextGenMinds.Api.Shared.Persistence;

/// <summary>The single application DbContext. Modules add their entities and schemas to it.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
