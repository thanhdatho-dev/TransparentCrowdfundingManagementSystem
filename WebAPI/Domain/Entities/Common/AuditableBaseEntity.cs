
namespace Domain.Entities.Common
{
    public abstract class AuditableBaseEntity : BaseEntity
    {
        public string CreatedBy { get; set; } = null!;
        public DateTime Created { get; set; }
        // Null until the entity is first modified (mirrors LastModified). A freshly-created
        // aggregate has a creator but no modifier yet.
        public string? LastModifiedBy { get; set; }
        public DateTime? LastModified { get; set; }
    }
}
