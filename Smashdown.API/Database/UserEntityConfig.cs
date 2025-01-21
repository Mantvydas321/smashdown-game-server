using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Smashdown.API.Database;

public class UserEntityConfig : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder
            .HasKey(x => x.Id);

        builder
            .Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder
            .Property(x => x.Username)
            .HasMaxLength(40)
            .IsRequired();

        builder
            .Property(x => x.PhoneNumber)
            .HasMaxLength(10)
            .IsRequired();
    }
}