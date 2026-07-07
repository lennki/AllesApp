using System;
using System.Globalization;
using Xunit;
using AllesApp.Converters;

namespace AllesApp.UnitTests.Converters
{
    public class InvertedBoolConverterTests
    {
        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void Convert_BooleanInput_ReturnsInverted(bool input, bool expected)
        {
            // Arrange
            var converter = new InvertedBoolConverter();

            // Act
            var result = converter.Convert(input, typeof(bool), null!, CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_NonBooleanInput_ReturnsOriginalValue()
        {
            // Arrange
            var converter = new InvertedBoolConverter();
            var input = "not a bool";

            // Act
            var result = converter.Convert(input, typeof(bool), null!, CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal(input, result);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void ConvertBack_BooleanInput_ReturnsInverted(bool input, bool expected)
        {
            // Arrange
            var converter = new InvertedBoolConverter();

            // Act
            var result = converter.ConvertBack(input, typeof(bool), null!, CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        public void ConvertBack_NonBooleanInput_ReturnsOriginalValue()
        {
            // Arrange
            var converter = new InvertedBoolConverter();
            var input = 123;

            // Act
            var result = converter.ConvertBack(input, typeof(bool), null!, CultureInfo.InvariantCulture);

            // Assert
            Assert.Equal(input, result);
        }
    }
}