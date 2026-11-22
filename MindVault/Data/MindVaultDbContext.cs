using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using MindVault.Models;

namespace MindVault.Data;

public partial class MindVaultDbContext : DbContext
{
    public MindVaultDbContext(DbContextOptions<MindVaultDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Document> Documents { get; set; }

    public virtual DbSet<Documentchunk> Documentchunks { get; set; }

    public virtual DbSet<Folder> Folders { get; set; }

    public virtual DbSet<Note> Notes { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.Folder).WithMany(p => p.Documents)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("document_ibfk_1");

            entity.HasOne(d => d.User).WithMany(p => p.Documents).HasConstraintName("FK_Document_User");

            entity.HasMany(d => d.Categories).WithMany(p => p.Documents)
                .UsingEntity<Dictionary<string, object>>(
                    "Documentcategory",
                    r => r.HasOne<Category>().WithMany()
                        .HasForeignKey("CategoryId")
                        .HasConstraintName("documentcategory_ibfk_2"),
                    l => l.HasOne<Document>().WithMany()
                        .HasForeignKey("DocumentId")
                        .HasConstraintName("documentcategory_ibfk_1"),
                    j =>
                    {
                        j.HasKey("DocumentId", "CategoryId").HasName("PRIMARY");
                        j.ToTable("documentcategory");
                        j.HasIndex(new[] { "CategoryId" }, "CategoryId");
                    });
        });

        modelBuilder.Entity<Documentchunk>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasOne(d => d.Document).WithMany(p => p.Documentchunks).HasConstraintName("documentchunk_ibfk_1");
        });

        modelBuilder.Entity<Folder>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.ParentFolder).WithMany(p => p.InverseParentFolder)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("folder_ibfk_1");

            entity.HasOne(d => d.User).WithMany(p => p.Folders).HasConstraintName("FK_Folder_User");
        });

        modelBuilder.Entity<Note>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(d => d.Folder).WithMany(p => p.Notes)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("note_ibfk_1");

            entity.HasOne(d => d.User).WithMany(p => p.Notes).HasConstraintName("FK_Note_User");

            entity.HasMany(d => d.Categories).WithMany(p => p.Notes)
                .UsingEntity<Dictionary<string, object>>(
                    "Notecategory",
                    r => r.HasOne<Category>().WithMany()
                        .HasForeignKey("CategoryId")
                        .HasConstraintName("notecategory_ibfk_2"),
                    l => l.HasOne<Note>().WithMany()
                        .HasForeignKey("NoteId")
                        .HasConstraintName("notecategory_ibfk_1"),
                    j =>
                    {
                        j.HasKey("NoteId", "CategoryId").HasName("PRIMARY");
                        j.ToTable("notecategory");
                        j.HasIndex(new[] { "CategoryId" }, "CategoryId");
                    });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
