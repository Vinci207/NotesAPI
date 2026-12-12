using Microsoft.EntityFrameworkCore;

public class NotesDb(DbContextOptions<NotesDb> options)
    : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Note> Notes => Set<Note>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Account>()
            .HasIndex(a => a.Email)
            .IsUnique();
    }
}
