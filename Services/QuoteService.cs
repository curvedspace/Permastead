using System.Data;

using DataAccess.Repositories;

using Models;

namespace Services
{
    public static class QuoteService
    {
        /// <summary>
        /// Gets a random quotation from the database.
        /// </summary>
        public static Quote GetRandomQuote(ServiceMode mode)
        {
            return new QuoteRepository(mode.Connections()).GetRandomQuote();
        }
        
        public static DataTable GetAllQuotes(ServiceMode mode)
        {
            return new QuoteRepository(mode.Connections()).GetAll();
        }
        
        public static bool DeleteQuote(ServiceMode mode, Quote quote)
        {
            return new QuoteRepository(mode.Connections()).Delete(quote);
        }
        
        public static bool AddQuote(ServiceMode mode, Quote quote)
        {
            return new QuoteRepository(mode.Connections()).Insert(quote);
        }
    }
}
