using System.ComponentModel.DataAnnotations;

namespace JournalApp.Models
{
    
    // Local Device Profile.
    // Represents the system owner on this device.
    public class User
    {
        public int Id { get; set; }

        // [SECURITY]: Stores state of the app-level PIN protection.
        public bool HasJournalPin { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;

        // [NAVIGATION]: One-to-Many Relationship. 
        // This local profile 'owns' all journal entries on this device.
        public virtual ICollection<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();
    }
}