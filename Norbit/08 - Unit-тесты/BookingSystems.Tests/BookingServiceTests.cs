using Microsoft.VisualStudio.TestTools.UnitTesting;
using BookingSystem;
using System;
using System.Collections.Generic;

namespace BookingSystem.Tests
{
    #region Fake Classes

    public class FakeEventRepository : IEventRepository
    {
        public bool ExistsResult { get; set; } = true;
        public int AvailableSeats { get; set; } = 100;

        public int ReserveSeatsCallCount { get; private set; }
        public int ReleaseSeatsCallCount { get; private set; }

        public bool Exists(int eventId) => ExistsResult;
        public int GetAvailableSeats(int eventId) => AvailableSeats;
        public void ReserveSeats(int eventId, int seatsCount) => ReserveSeatsCallCount++;
        public void ReleaseSeats(int eventId, int seatsCount) => ReleaseSeatsCallCount++;
    }

    public class FakeBookingRepository : IBookingRepository
    {
        public List<Booking> SavedBookings { get; } = new();
        public void Save(Booking booking) => SavedBookings.Add(booking);
    }

    public class FakePaymentService : IPaymentService
    {
        public bool ChargeResult { get; set; } = true;
        public Exception? ExceptionToThrow { get; set; }

        public int ChargeCallCount { get; private set; }
        public string? LastChargedEmail { get; private set; }
        public decimal LastChargedAmount { get; private set; }

        public bool Charge(string customerEmail, decimal amount)
        {
            ChargeCallCount++;
            LastChargedEmail = customerEmail;
            LastChargedAmount = amount;

            if (ExceptionToThrow != null)
                throw ExceptionToThrow;

            return ChargeResult;
        }
    }

    public class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
    }

    public class FakeBookingIdGenerator : IBookingIdGenerator
    {
        public Guid IdToReturn { get; set; } = Guid.NewGuid();
        public Guid Create() => IdToReturn;
    }

    #endregion

    #region Test Class

    [TestClass]
    public class BookingServiceTests
    {
        #region Fields & Setup

        private FakeEventRepository _fakeEventRepo = null!;
        private FakeBookingRepository _fakeBookingRepo = null!;
        private FakePaymentService _fakePaymentService = null!;
        private FakeClock _fakeClock = null!;
        private FakeBookingIdGenerator _fakeIdGen = null!;
        private BookingService _service = null!;

        [TestInitialize]
        public void Setup()
        {
            _fakeEventRepo = new FakeEventRepository();
            _fakeBookingRepo = new FakeBookingRepository();
            _fakePaymentService = new FakePaymentService();
            _fakeClock = new FakeClock();
            _fakeIdGen = new FakeBookingIdGenerator();

            _service = new BookingService(
                _fakeEventRepo,
                _fakeBookingRepo,
                _fakePaymentService,
                _fakeClock,
                _fakeIdGen);
        }

        private BookingRequest CreateValidRequest(int seats = 2, decimal price = 100)
        {
            return new BookingRequest(1, "test@example.com", seats, price);
        }

        #endregion

        #region Success Scenarios

        /// <summary>
        /// Проверяет успешное создание бронирования.
        /// </summary>
        [TestMethod]
        public void CreateBooking_Success_ReturnsConfirmedBooking()
        {
            // Arrange
            var request = CreateValidRequest(2, 150);
            var expectedId = Guid.NewGuid();
            var expectedTime = new DateTimeOffset(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);

            _fakeIdGen.IdToReturn = expectedId;
            _fakeClock.UtcNow = expectedTime;
            _fakePaymentService.ChargeResult = true;

            // Act
            var result = _service.CreateBooking(request);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(expectedId, result.Id);
            Assert.AreEqual(expectedTime, result.CreatedAt);
            Assert.AreEqual(2, result.SeatsCount);
            Assert.AreEqual(300, result.TotalAmount);
            Assert.AreEqual(BookingStatus.Confirmed, result.Status);

            Assert.AreEqual(1, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(0, _fakeEventRepo.ReleaseSeatsCallCount);
            Assert.AreEqual(1, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual("test@example.com", _fakePaymentService.LastChargedEmail);
            Assert.AreEqual(300, _fakePaymentService.LastChargedAmount);
            Assert.AreEqual(1, _fakeBookingRepo.SavedBookings.Count);
            Assert.AreEqual(BookingStatus.Confirmed, _fakeBookingRepo.SavedBookings[0].Status);
        }

        #endregion

        #region Payment Failure Scenarios

        /// <summary>
        /// Проверяет поведение при отказе платежной системы (Charge возвращает false).
        /// </summary>
        [TestMethod]
        public void CreateBooking_PaymentFails_ReturnsPaymentFailedBookingAndReleasesSeats()
        {
            // Arrange
            var request = CreateValidRequest();
            _fakePaymentService.ChargeResult = false;

            // Act
            var result = _service.CreateBooking(request);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(BookingStatus.PaymentFailed, result.Status);
            Assert.AreEqual(1, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(1, _fakeEventRepo.ReleaseSeatsCallCount);
            Assert.AreEqual(1, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual(1, _fakeBookingRepo.SavedBookings.Count);
            Assert.AreEqual(BookingStatus.PaymentFailed, _fakeBookingRepo.SavedBookings[0].Status);
        }

        /// <summary>
        /// Проверяет поведение при выбросе исключения платежной системой.
        /// </summary>
        [TestMethod]
        public void CreateBooking_PaymentThrowsException_ReleasesSeatsAndRethrows()
        {
            // Arrange
            var request = CreateValidRequest();
            var expectedException = new InvalidOperationException("Payment gateway error");
            _fakePaymentService.ExceptionToThrow = expectedException;

            // Act & Assert
            var ex = Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));
            Assert.AreEqual(expectedException.Message, ex.Message);

            Assert.AreEqual(1, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(1, _fakeEventRepo.ReleaseSeatsCallCount);
            Assert.AreEqual(1, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual(0, _fakeBookingRepo.SavedBookings.Count);
        }

        #endregion

        #region Validation & Availability Scenarios

        /// <summary>
        /// Проверяет выброс исключения при некорректном количестве мест.
        /// </summary>
        [DataTestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        [DataRow(11)]
        [DataRow(100)]
        public void CreateBooking_InvalidSeatsCount_ThrowsArgumentOutOfRangeException(int invalidSeats)
        {
            // Arrange
            var request = CreateValidRequest(seats: invalidSeats);

            // Act & Assert
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => _service.CreateBooking(request));
            Assert.AreEqual(0, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(0, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual(0, _fakeBookingRepo.SavedBookings.Count);
        }

        /// <summary>
        /// Проверяет выброс исключения, если мероприятие не существует.
        /// </summary>
        [TestMethod]
        public void CreateBooking_EventDoesNotExist_ThrowsInvalidOperationException()
        {
            // Arrange
            var request = CreateValidRequest();
            _fakeEventRepo.ExistsResult = false;

            // Act & Assert
            Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));
            Assert.AreEqual(0, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(0, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual(0, _fakeBookingRepo.SavedBookings.Count);
        }

        /// <summary>
        /// Проверяет выброс исключения при недостатке свободных мест.
        /// </summary>
        [TestMethod]
        public void CreateBooking_NotEnoughSeats_ThrowsInvalidOperationException()
        {
            // Arrange
            var request = CreateValidRequest(seats: 5);
            _fakeEventRepo.ExistsResult = true;
            _fakeEventRepo.AvailableSeats = 4;

            // Act & Assert
            Assert.ThrowsException<InvalidOperationException>(() => _service.CreateBooking(request));
            Assert.AreEqual(0, _fakeEventRepo.ReserveSeatsCallCount);
            Assert.AreEqual(0, _fakePaymentService.ChargeCallCount);
            Assert.AreEqual(0, _fakeBookingRepo.SavedBookings.Count);
        }

        #endregion

        #region Calculation Scenarios

        /// <summary>
        /// Проверяет корректность расчета итоговой суммы.
        /// </summary>
        [DataTestMethod]
        [DataRow(1, 100, 100)]
        [DataRow(2, 500, 1000)]
        [DataRow(3, 1250, 3750)]
        public void CreateBooking_CalculatesTotalAmountCorrectly(int seats, decimal price, decimal expectedTotal)
        {
            // Arrange
            var request = CreateValidRequest(seats, price);

            // Act
            var result = _service.CreateBooking(request);

            // Assert
            Assert.AreEqual(expectedTotal, result.TotalAmount);
            Assert.AreEqual(expectedTotal, _fakePaymentService.LastChargedAmount);
        }

        #endregion
    }

    #endregion
}