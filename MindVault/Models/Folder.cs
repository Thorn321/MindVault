using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MindVault.Models;

[Table("folder")]
[Index("UserId", Name = "IX_Folder_UserId")]
[Index("ParentFolderId", Name = "ParentFolderId")]
public partial class Folder
{
    [Key]
    public int Id { get; set; }

    [StringLength(255)]
    public string Name { get; set; } = null!;

    public int? ParentFolderId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public int? UserId { get; set; }

    [InverseProperty("Folder")]
    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();

    [InverseProperty("ParentFolder")]
    public virtual ICollection<Folder> InverseParentFolder { get; set; } = new List<Folder>();

    [InverseProperty("Folder")]
    public virtual ICollection<Note> Notes { get; set; } = new List<Note>();

    [ForeignKey("ParentFolderId")]
    [InverseProperty("InverseParentFolder")]
    public virtual Folder? ParentFolder { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Folders")]
    public virtual User? User { get; set; }
}
