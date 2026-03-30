using GSTM.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Member> Members { get; set; }
        public DbSet<Group> Groups { get; set; }
        public DbSet<GroupMember> GroupMembers { get; set; }
        public DbSet<AppTask> Tasks { get; set; }
        public DbSet<Subtask> Subtasks { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Notification> Notifications { get; set; }  
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<PrivateMessage> PrivateMessages { get; set; }
        public DbSet<TaskAttachment> TaskAttachments { get; set; }
        public DbSet<TaskHistory> TaskHistory { get; set; }
        public DbSet<OtpCode> OtpCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Member>()
                .HasKey(m => m.MemberId);
            modelBuilder.Entity<Member>()
                .Property(m => m.MemberId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<Member>()
                .Property(m => m.Image)
                .IsRequired(false);
            modelBuilder.Entity<Member>()
                .Property(m => m.ImageHash)
                .IsRequired(false);
            modelBuilder.Entity<Member>()
                .Property(m => m.Description)
                .IsRequired(false);
            modelBuilder.Entity<Member>()
                .Property(m => m.PhoneNumber)
                .IsRequired(false);

            modelBuilder.Entity<Group>()
                .HasKey(g => g.GroupId);
            modelBuilder.Entity<Group>()
                .Property(g => g.GroupId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<Group>()
                .HasOne(g => g.Leader)
                .WithMany()
                .HasForeignKey(g => g.LeaderId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<GroupMember>()
                .HasKey(gm => gm.GroupMemberId);
            modelBuilder.Entity<GroupMember>()
                .Property(gm => gm.GroupMemberId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<GroupMember>()
                .HasOne(gm => gm.Group)
                .WithMany(g => g.GroupMembers)
                .HasForeignKey(gm => gm.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<GroupMember>()
                .HasOne(gm => gm.Member)
                .WithMany(m => m.GroupMembers)
                .HasForeignKey(gm => gm.MemberId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AppTask>()
                .HasKey(t => t.TaskId);
            modelBuilder.Entity<AppTask>()
                .Property(t => t.TaskId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<AppTask>()
                .HasOne(t => t.Group)
                .WithMany(g => g.Tasks)
                .HasForeignKey(t => t.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AppTask>()
                .HasOne(t => t.AssignedMember)
                .WithMany()
                .HasForeignKey(t => t.AssignedMemberId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);
            modelBuilder.Entity<AppTask>()
                .HasOne(t => t.Reviewer)
                .WithMany()
                .HasForeignKey(t => t.ReviewerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            modelBuilder.Entity<Subtask>()
                .HasKey(st => st.SubtaskId);
            modelBuilder.Entity<Subtask>()
                .Property(st => st.SubtaskId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<Subtask>()
                .HasOne(st => st.Task)
                .WithMany(t => t.Subtasks)
                .HasForeignKey(st => st.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Subtask>()
                .HasOne(st => st.AssignedMember)
                .WithMany()
                .HasForeignKey(st => st.AssignedMemberId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);
            modelBuilder.Entity<Subtask>()
                .HasOne(st => st.Reviewer)
                .WithMany()
                .HasForeignKey(st => st.ReviewerId)
                .OnDelete(DeleteBehavior.NoAction)
                .IsRequired(false);

            modelBuilder.Entity<Message>()
                .HasKey(m => m.MessageId);
            modelBuilder.Entity<Message>()
                .Property(m => m.MessageId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Group)
                .WithMany(g => g.Messages)
                .HasForeignKey(m => m.GroupId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<Notification>()
                .HasKey(n => n.NotificationId);
            modelBuilder.Entity<Notification>()
                .Property(n => n.NotificationId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Member)
                .WithMany()
                .HasForeignKey(n => n.MemberId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RefreshToken>()
                .HasKey(rt => rt.Id);
            modelBuilder.Entity<RefreshToken>()
                .Property(rt => rt.Id)
                .HasMaxLength(50)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<RefreshToken>()
                .HasOne(rt => rt.User)
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PrivateMessage>()
                .HasKey(pm => pm.MessageId);
            modelBuilder.Entity<PrivateMessage>()
                .Property(pm => pm.MessageId)
                .HasMaxLength(12)
                .ValueGeneratedOnAdd();
            modelBuilder.Entity<PrivateMessage>()
                .HasOne(pm => pm.Sender)
                .WithMany()
                .HasForeignKey(pm => pm.SenderId)
                .OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<PrivateMessage>()
                .HasOne(pm => pm.Receiver)
                .WithMany()
                .HasForeignKey(pm => pm.ReceiverId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TaskAttachment>()
                .HasOne(ta => ta.Task)
                .WithMany()
                .HasForeignKey(ta => ta.TaskId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TaskAttachment>()
                .HasOne(ta => ta.Subtask)
                .WithMany()
                .HasForeignKey(ta => ta.SubtaskId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<TaskHistory>()
                .HasOne(th => th.Task)
                .WithMany()
                .HasForeignKey(th => th.TaskId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TaskHistory>()
                .HasOne(th => th.Subtask)
                .WithMany()
                .HasForeignKey(th => th.SubtaskId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<OtpCode>(entity =>
            {
                entity.ToTable("OtpCodes");
                entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
                entity.Property(e => e.Code).IsRequired().HasMaxLength(6);
                entity.Property(e => e.CreatedAt).IsRequired();
                entity.Property(e => e.ExpiresAt).IsRequired();
                entity.Property(e => e.IsUsed).IsRequired().HasDefaultValue(false);
            });
        }
    }
}