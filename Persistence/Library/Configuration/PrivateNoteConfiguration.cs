using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class PrivateNoteConfiguration: IEntityTypeConfiguration<PrivateNote>
{
  public void Configure(EntityTypeBuilder<PrivateNote> builder)
  {
    builder
      .HasIndex(entity => new { entity.CampaignId, entity.AuthorId });
    builder
      .HasOne(entity => entity.Author)
      .WithMany()
      .HasForeignKey(entity => entity.AuthorId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
