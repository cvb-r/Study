using System;

namespace BookingSystem
{
    #region Models & Enums

    /// <summary>
    /// Статус бронирования.
    /// </summary>
    public enum BookingStatus
    {
        Confirmed,
        PaymentFailed
    }

    /// <summary>
    /// Запрос на создание бронирования.
    /// </summary>
    public sealed record BookingRequest(
        int EventId,
        string CustomerEmail,
        int SeatsCount,
        decimal PricePerSeat);

    /// <summary>
    /// Модель успешно созданного бронирования.
    /// </summary>
    public sealed record Booking(
        Guid Id,
        int EventId,
        string CustomerEmail,
        int SeatsCount,
        decimal TotalAmount,
        DateTimeOffset CreatedAt,
        BookingStatus Status);

    #endregion

    #region Interfaces

    public interface IEventRepository
    {
        bool Exists(int eventId);
        int GetAvailableSeats(int eventId);
        void ReserveSeats(int eventId, int seatsCount);
        void ReleaseSeats(int eventId, int seatsCount);
    }

    public interface IBookingRepository
    {
        void Save(Booking booking);
    }

    public interface IPaymentService
    {
        bool Charge(string customerEmail, decimal amount);
    }

    public interface IClock
    {
        DateTimeOffset UtcNow { get; }
    }

    public interface IBookingIdGenerator
    {
        Guid Create();
    }

    #endregion

    #region BookingService Class

    public sealed class BookingService
    {
        #region Fields & Constructor

        private readonly IEventRepository _eventRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IPaymentService _paymentService;
        private readonly IClock _clock;
        private readonly IBookingIdGenerator _idGenerator;

        public BookingService(
            IEventRepository eventRepository,
            IBookingRepository bookingRepository,
            IPaymentService paymentService,
            IClock clock,
            IBookingIdGenerator idGenerator)
        {
            _eventRepository = eventRepository ?? throw new ArgumentNullException(nameof(eventRepository));
            _bookingRepository = bookingRepository ?? throw new ArgumentNullException(nameof(bookingRepository));
            _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _idGenerator = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Создает бронирование с проверками валидации, доступности мест и оплаты.
        /// </summary>
        public Booking CreateBooking(BookingRequest request)
        {
            #region Validation

            if (request == null)
                throw new ArgumentNullException(nameof(request));

            if (request.EventId <= 0)
                throw new ArgumentException("EventId должен быть больше нуля.", nameof(request));

            if (string.IsNullOrWhiteSpace(request.CustomerEmail) || !request.CustomerEmail.Contains("@"))
                throw new ArgumentException("Некорректный email.", nameof(request));

            if (request.SeatsCount < 1 || request.SeatsCount > 10)
                throw new ArgumentOutOfRangeException(nameof(request), "Количество мест должно быть от 1 до 10.");

            if (request.PricePerSeat <= 0)
                throw new ArgumentOutOfRangeException(nameof(request), "Цена за место должна быть больше нуля.");

            #endregion

            #region Availability Check

            if (!_eventRepository.Exists(request.EventId))
                throw new InvalidOperationException("Мероприятие не существует.");

            if (_eventRepository.GetAvailableSeats(request.EventId) < request.SeatsCount)
                throw new InvalidOperationException("Недостаточно свободных мест.");

            #endregion

            #region Processing

            var totalAmount = request.SeatsCount * request.PricePerSeat;
            var bookingId = _idGenerator.Create();
            var now = _clock.UtcNow;

            _eventRepository.ReserveSeats(request.EventId, request.SeatsCount);

            bool isPaymentSuccessful;

            try
            {
                isPaymentSuccessful = _paymentService.Charge(request.CustomerEmail, totalAmount);
            }
            catch
            {
                _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);
                throw;
            }

            var booking = isPaymentSuccessful
                ? new Booking(bookingId, request.EventId, request.CustomerEmail, request.SeatsCount, totalAmount, now, BookingStatus.Confirmed)
                : new Booking(bookingId, request.EventId, request.CustomerEmail, request.SeatsCount, totalAmount, now, BookingStatus.PaymentFailed);

            if (!isPaymentSuccessful)
            {
                _eventRepository.ReleaseSeats(request.EventId, request.SeatsCount);
            }

            _bookingRepository.Save(booking);
            return booking;

            #endregion
        }

        #endregion
    }

    #endregion
}