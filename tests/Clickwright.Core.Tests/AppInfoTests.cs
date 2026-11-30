using System;
using System.Collections.Generic;
using System.Text;

namespace Clickwright.Core.Tests
{
    public class AppInfoTests
    {
        [Fact]
        public void Name_IsClickwright()
        {
            Assert.Equal("Clickwright", AppInfo.Name);
        }
    }
}
