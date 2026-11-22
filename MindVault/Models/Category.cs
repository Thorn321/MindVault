using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MindVault.Models;

[Table("category")]
[Index("Name", Name = "Name", IsUnique = true)]
public partial class Category
{
    [Key]
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    [ForeignKey("CategoryId")]
    [InverseProperty("Categories")]
    public virtual ICollection<Document> Documents { get; set; } = new List<Document>();

    [ForeignKey("CategoryId")]
    [InverseProperty("Categories")]
    public virtual ICollection<Note> Notes { get; set; } = new List<Note>();
}
