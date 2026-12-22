using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsyncHypotheek.Developer.Features.Developer;

public sealed class DeveloperWorkflowConfiguration : IEntityTypeConfiguration<DeveloperWorkflow>
{
    public void Configure(EntityTypeBuilder<DeveloperWorkflow> builder)
    {
        builder.HasKey(x => x.WorkflowId);
        builder.Property(x => x.ActionKey).IsRequired();
        builder.Property(x => x.ActionVersion).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.CommandPayload).IsRequired();
        builder.HasIndex(x => new { x.ActionKey, x.CreatedAt });
        builder.HasIndex(x => new { x.ActionKey, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => x.LastUpdated);
        builder.HasMany(x => x.Steps).WithOne().HasForeignKey(x => x.WorkflowId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class DeveloperWorkflowStepConfiguration : IEntityTypeConfiguration<DeveloperWorkflowStep>
{
    public void Configure(EntityTypeBuilder<DeveloperWorkflowStep> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.Topic).IsRequired();
        builder.Property(x => x.Payload).IsRequired();
        builder.HasIndex(x => new { x.WorkflowId, x.ObservedAt });
    }
}
