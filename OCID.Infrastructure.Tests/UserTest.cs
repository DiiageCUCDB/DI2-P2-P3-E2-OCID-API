using System;
using System.Collections.Generic;
using System.Text;

namespace OCID.Infrastructure.Tests
{
    using OCID.Infrastructure.Entities;
    using Xunit;

    public class UserTests
    {
        [Fact]
        public void Constructor_ShouldGenerateId()
        {
            // Act
            var user = new User();

            // Assert
            Assert.NotEqual(Guid.Empty, user.Id);
        }

        [Fact]
        public void Constructor_ShouldInitializeTimestamps()
        {
            // Arrange
            var before = DateTimeOffset.UtcNow;

            // Act
            var user = new User();

            var after = DateTimeOffset.UtcNow;

            // Assert
            Assert.InRange(user.CreatedAt, before, after);
            Assert.InRange(user.UpdatedAt, before, after);
        }

        [Fact]
        public void Constructor_ShouldInitializeCollections()
        {
            // Act
            var user = new User();

            // Assert
            Assert.NotNull(user.UserRoles);
            Assert.NotNull(user.UserScopes);
            Assert.Empty(user.UserRoles);
            Assert.Empty(user.UserScopes);
        }

        [Fact]
        public void Properties_ShouldStoreAssignedValues()
        {
            // Arrange
            var user = new User
            {
                Email = "test@example.com",
                PasswordHash = "hashed-password",
                IsOverlord = true
            };

            // Assert
            Assert.Equal("test@example.com", user.Email);
            Assert.Equal("hashed-password", user.PasswordHash);
            Assert.True(user.IsOverlord);
        }

        [Fact]
        public void UpdatedAt_ShouldBeModifiable()
        {
            // Arrange
            var user = new User();
            var updatedAt = DateTimeOffset.UtcNow.AddMinutes(5);

            // Act
            user.UpdatedAt = updatedAt;

            // Assert
            Assert.Equal(updatedAt, user.UpdatedAt);
        }
    }

}
