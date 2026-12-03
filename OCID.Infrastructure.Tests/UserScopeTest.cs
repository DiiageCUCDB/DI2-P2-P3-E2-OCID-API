using System;
using System.Collections.Generic;
using System.Text;

namespace OCID.Infrastructure.Tests
{
    using OCID.Infrastructure.Entities;
    using Xunit;

    public class UserScopeTests
    {
        [Fact]
        public void Constructor_ShouldInitializeDefaultValues()
        {
            // Act
            var userScope = new UserScope();

            // Assert
            Assert.Null(userScope.User);
            Assert.Null(userScope.Scope);
            Assert.Null(userScope.GrantedBy);
            Assert.Null(userScope.GrantedById);
            Assert.Null(userScope.DeactivatedAt);
        }

        [Fact]
        public void Properties_ShouldStoreAssignedIds()
        {
            // Arrange
            var userId = Guid.NewGuid();
            var scopeId = Guid.NewGuid();
            var grantedById = Guid.NewGuid();

            // Act
            var userScope = new UserScope
            {
                UserId = userId,
                ScopeId = scopeId,
                GrantedById = grantedById
            };

            // Assert
            Assert.Equal(userId, userScope.UserId);
            Assert.Equal(scopeId, userScope.ScopeId);
            Assert.Equal(grantedById, userScope.GrantedById);
        }

        [Fact]
        public void GrantedAt_ShouldStoreAssignedDate()
        {
            // Arrange
            var grantedAt = DateTimeOffset.UtcNow;

            // Act
            var userScope = new UserScope
            {
                GrantedAt = grantedAt
            };

            // Assert
            Assert.Equal(grantedAt, userScope.GrantedAt);
        }

        [Fact]
        public void DeactivatedAt_ShouldBeNullable()
        {
            // Arrange
            var userScope = new UserScope();
            var deactivatedAt = DateTimeOffset.UtcNow;

            // Act
            userScope.DeactivatedAt = deactivatedAt;

            // Assert
            Assert.Equal(deactivatedAt, userScope.DeactivatedAt);

            // Act
            userScope.DeactivatedAt = null;

            // Assert
            Assert.Null(userScope.DeactivatedAt);
        }

        [Fact]
        public void NavigationProperties_ShouldBeAssignable()
        {
            // Arrange
            var user = new User();
            var scope = new Scope();
            var grantedBy = new User();

            // Act
            var userScope = new UserScope
            {
                User = user,
                Scope = scope,
                GrantedBy = grantedBy
            };

            // Assert
            Assert.Same(user, userScope.User);
            Assert.Same(scope, userScope.Scope);
            Assert.Same(grantedBy, userScope.GrantedBy);
        }
    }

}
