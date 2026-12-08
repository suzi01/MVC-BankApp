using Microsoft.EntityFrameworkCore;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

public static class MockDbHelper
{
        public static Mock<DbSet<T>> Create<T>(List<T> data) where T : class
        {
            var queryable = data.AsQueryable();
            var set = new Mock<DbSet<T>>();
            set.As<IQueryable<T>>().Setup(m => m.Provider).Returns(queryable.Provider);
            set.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
            set.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
            set.As<IEnumerable<T>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());
            set.Setup(m => m.Add(It.IsAny<T>())).Callback<T>(data.Add);
            return set;
        }
    
}