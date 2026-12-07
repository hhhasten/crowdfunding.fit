using CrowdfundingPlatform.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CrowdfundingPlatform.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories { get; set; }
    public DbSet<Project> Projects { get; set; }
    public DbSet<Reward> Rewards { get; set; }
    public DbSet<Contribution> Contributions { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<DeliveryDetails> DeliveryDetails { get; set; }
    public DbSet<ModerationDecision> ModerationDecisions { get; set; }
    public DbSet<ProjectUpdate> ProjectUpdates { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        // зв'язок один до багатьох: автор -> проєкти
        // restrict щоб запобігти каскадному видаленню проєктів при видаленні автора
        builder.Entity<Project>()
            .HasOne(p => p.Author)
            .WithMany(u => u.CreatedProjects)
            .HasForeignKey(p => p.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
            
        // зв'язок один до багатьох: спонсор -> внески
        // restrict для збереження історії фінансових операцій та внесків
        builder.Entity<Contribution>()
             .HasOne(c => c.Sponsor)
             .WithMany(u => u.Contributions)
             .HasForeignKey(c => c.SponsorId)
             .OnDelete(DeleteBehavior.Restrict);
            
        // зв'язок: модератор -> рішення модерації
        builder.Entity<ModerationDecision>()
            .HasOne(m => m.Moderator)
            .WithMany().HasForeignKey(m => m.ModeratorId)
            .OnDelete(DeleteBehavior.Restrict);

        // зв'язок один до одного: внесок -> деталі доставки
        builder.Entity<Contribution>()
            .HasOne(c => c.DeliveryDetails)
            .WithOne(d => d.Contribution)
            .HasForeignKey<DeliveryDetails>(d => d.ContributionId)
            .OnDelete(DeleteBehavior.Cascade);

        // зв'язок: проєкт -> виплата автору
        builder.Entity<Transaction>()
            .HasOne(t => t.Project)
            .WithMany()
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}