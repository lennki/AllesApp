using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using AllesApp.Models;
using AllesApp.Models.InMemory;

namespace AllesApp.UnitTests.Models.InMemory
{
    // A simple derived entity for testing
    public class TestEntity : Entity
    {
        public string Name { get; set; }
    }

    public class InMemoryRepositoryTests
    {
        [Fact]
        public async Task AddAsync_GeneratesIdAndSettingCreatedAt()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            var entity = new TestEntity { Id = Guid.Empty, Name = "Test" };

            // Act
            var addedEntity = await repository.AddAsync(entity);

            // Assert
            Assert.NotEqual(Guid.Empty, addedEntity.Id);
            Assert.True(addedEntity.CreatedAt <= DateTime.UtcNow);
            Assert.Equal("Test", addedEntity.Name);
        }

        [Fact]
        public async Task GetAsync_ReturnsCorrectEntity()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            var expectedEntity = new TestEntity { Id = Guid.NewGuid(), Name = "Test 123" };
            await repository.AddAsync(expectedEntity);

            // Act
            var retrievedEntity = await repository.GetAsync(expectedEntity.Id);

            // Assert
            Assert.NotNull(retrievedEntity);
            Assert.Equal(expectedEntity.Id, retrievedEntity.Id);
            Assert.Equal(expectedEntity.Name, retrievedEntity.Name);
        }

        [Fact]
        public async Task GetAsync_MissingEntity_ReturnsNull()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();

            // Act
            var retrievedEntity = await repository.GetAsync(Guid.NewGuid());

            // Assert
            Assert.Null(retrievedEntity);
        }

        [Fact]
        public async Task GetAllAsync_ReturnsAllEntities()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            await repository.AddAsync(new TestEntity { Name = "First" });
            await repository.AddAsync(new TestEntity { Name = "Second" });

            // Act
            var entities = (await repository.GetAllAsync()).ToList();

            // Assert
            Assert.Equal(2, entities.Count);
            Assert.Contains(entities, e => e.Name == "First");
            Assert.Contains(entities, e => e.Name == "Second");
        }

        [Fact]
        public async Task UpdateAsync_ExistingEntity_UpdatesAndSetsUpdatedAt()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            var entity = new TestEntity { Name = "Initial Name" };
            await repository.AddAsync(entity);

            var originalUpdatedAt = entity.UpdatedAt;

            // Wait slightly so UpdatedAt differs from CreatedAt/original
            await Task.Delay(10); 

            entity.Name = "Updated Name";

            // Act
            var updatedEntity = await repository.UpdateAsync(entity);
            var retrievedEntity = await repository.GetAsync(entity.Id);

            // Assert
            Assert.Equal("Updated Name", retrievedEntity.Name);
            Assert.NotNull(retrievedEntity.UpdatedAt);
            Assert.NotEqual(originalUpdatedAt, retrievedEntity.UpdatedAt);
        }

        [Fact]
        public async Task UpdateAsync_MissingEntity_ThrowsKeyNotFoundException()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            var entity = new TestEntity { Id = Guid.NewGuid(), Name = "Unknown" };

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => repository.UpdateAsync(entity));
        }

        [Fact]
        public async Task DeleteAsync_ExistingEntity_RemovesEntity()
        {
            // Arrange
            var repository = new InMemoryRepository<TestEntity>();
            var entity = new TestEntity { Name = "To Delete" };
            await repository.AddAsync(entity);

            // Act
            await repository.DeleteAsync(entity.Id);
            var retrievedEntity = await repository.GetAsync(entity.Id);

            // Assert
            Assert.Null(retrievedEntity);
        }
    }
}