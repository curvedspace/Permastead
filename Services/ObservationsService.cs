using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using DataAccess.Repositories;
using Models;

namespace Services
{
    public static class ObservationsService
    {
        public static List<Observation> GetObservations(ServiceMode mode)
        {
            return new ObservationRepository(mode.Connections()).GetObservations();
        }

        public static List<Observation> GetObservationsForAllEntities(ServiceMode mode)
        {
            // get base observations
            var observations = GetObservations(mode);
            
            // now get planting observations, convert to Observation objects
            var plantingObs = PlantingsService.GetPlantingObservations(mode);
            var seedPacketObs = PlantingsService.GetSeedPacketObservations(mode);
            var personObs = PersonService.GetAllPersonObservations(mode);
            var animalsObs = AnimalService.GetAnimalObservations(mode);
            var invObs = InventoryService.GetAllInventoryObservations(mode);
            var presObs = FoodPreservationService.GetAllPreservationObservations(mode);
            
            // add the planting observations 
            foreach (var po in plantingObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = po.AsOfDate,
                    Author = po.Author,
                    Annotation = "(PG:" + po.Planting.Description + ")",
                    Comment = po.Comment,
                    CommentType = po.CommentType,
                    CreationDate = po.CreationDate,
                    EndDate = po.EndDate,
                    Id = po.Id,
                    StartDate = po.StartDate
                };
                
                observations.Add(newObs);
            }
            
            // add the seed packet observations
            foreach (var po in seedPacketObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = po.AsOfDate,
                    Author = po.Author,
                    Annotation = "(S:" + po.SeedPacket.Description + ")",
                    Comment = po.Comment,
                    CommentType = po.CommentType,
                    CreationDate = po.CreationDate,
                    EndDate = po.EndDate,
                    Id = po.Id,
                    StartDate = po.StartDate
                };
                
                observations.Add(newObs);
            }
            
            // add the people observations 
            foreach (var po in personObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = po.AsOfDate,
                    Author = po.Author,
                    Annotation = "(C:" + po.Person.FullName() + ")",
                    Comment =  po.Comment,
                    CommentType = po.CommentType,
                    CreationDate = po.CreationDate,
                    EndDate = po.EndDate,
                    Id = po.Id,
                    StartDate = po.StartDate
                };
                
                observations.Add(newObs);
            }
            
            // add the animal observations 
            foreach (var ao in animalsObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = ao.AsOfDate,
                    Author = ao.Author,
                    Annotation = "(A:" + ao.Animal.Name + ")",
                    Comment =  ao.Comment,
                    CommentType = ao.CommentType,
                    CreationDate = ao.CreationDate,
                    EndDate = ao.EndDate,
                    Id = ao.Id,
                    StartDate = ao.StartDate
                };
                
                observations.Add(newObs);
            }
            
            // add the inventory observations 
            foreach (var io in invObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = io.AsOfDate,
                    Author = io.Author,
                    Annotation = "(I:" + io.Inventory.Description + ")",
                    Comment = io.Comment,
                    CommentType = io.CommentType,
                    CreationDate = io.CreationDate,
                    EndDate = io.EndDate,
                    Id = io.Id,
                    StartDate = io.StartDate
                };
                
                observations.Add(newObs);
            }
            
            // add the food preservation observations 
            foreach (var observation in presObs)
            {
                var newObs = new Observation()
                {
                    AsOfDate = observation.AsOfDate,
                    Author = observation.Author,
                    Annotation = "(PR:" + observation.FoodPreservation.Name + ")",
                    Comment = observation.Comment,
                    CommentType = observation.CommentType,
                    CreationDate = observation.CreationDate,
                    EndDate = observation.EndDate,
                    Id = observation.Id,
                    StartDate = observation.StartDate
                };
                
                observations.Add(newObs);
            }

            return observations;
        }
        
        public static List<CommentType> GetCommentTypes(ServiceMode mode)
        {
            var commentTypes = new CommentTypeRepository(mode.Connections()).GetAll();

            commentTypes = commentTypes.OrderBy(x => x.Description).ToList();
            
            return commentTypes;
        }

        public static bool InsertRecord(ServiceMode mode, Observation obs)
        {
            return new ObservationRepository(mode.Connections()).InsertObservation(obs);
        }
        
        /// <summary>
        /// Commits the observation record to the correct table.
        /// There are different tables depending on the observation type for updates.
        /// </summary>
        /// <param name="mode"></param>
        /// <param name="obs"></param>
        /// <returns></returns>
        public static bool CommitRecord(ServiceMode mode, Observation obs)
        {
            var db = mode.Connections();

            if (obs.Id == 0) return new ObservationRepository(db).InsertObservation(obs);

            return obs.CommentTypeId switch
            {
                4 => new AnimalRepository(db).UpdateAnimalObservation(obs),
                5 => new PersonRepository(db).UpdatePersonObservation(obs),
                6 => new SeedPacketRepository(db).UpdateSeedPacketObservation(obs),
                7 => new PlantingsRepository(db).UpdatePlantingObservation(obs),
                8 => new PreservationRepository(db).UpdatePreservationObservation(obs),
                9 => new InventoryRepository(db).UpdateInventoryObservation(obs),
                _ => new ObservationRepository(db).UpdateObservation(obs),
            };
        }

        public static long GetObservationWordCount(List<Observation> observations)
        {
            long wordCount = 0;

            foreach (Observation ob in observations)
            {
                int index = 0;
                
                // skip whitespace until first word
                while (index < ob.Comment.Length && char.IsWhiteSpace(ob.Comment[index]))
                    index++;

                while (index < ob.Comment.Length)
                {
                    // check if current char is part of a word
                    while (index < ob.Comment.Length && !char.IsWhiteSpace(ob.Comment[index]))
                        index++;

                    wordCount++;

                    // skip whitespace until next word
                    while (index < ob.Comment.Length && char.IsWhiteSpace(ob.Comment[index]))
                        index++;
                }
            }

            return wordCount;
        }

        public static Observation GetCurrentYearInReview(ServiceMode mode, int year)
        {
            // try to get the existing YIR record
            var obs = new ObservationRepository(mode.Connections()).GetYearInReviewObservation(year);
            
            if (obs == null)
            {
                // get a default year in review comment if none found
                obs = new Observation()
                {
                    AsOfDate = DateTime.Now,
                    Author = Person.Gaia(),
                    StartDate = new DateTime(year, 1, 1),
                    EndDate = new DateTime(year, 12, 31),
                    CommentType = new CommentType(),
                    Comment = ""
                };
            
                var commentTypes = GetCommentTypes(mode);

                foreach (var ct in commentTypes)
                {
                    if (ct.Code == "YIR")
                        obs.CommentType = ct;
                }

            }
            
            return obs;

        }

        public static Observation GetObservationById(ServiceMode mode, long id, string subType)
        {
            var db = mode.Connections();

            return subType switch
            {
                "Animal" => new AnimalRepository(db).GetObservationById(id),
                "Contact" => new PersonRepository(db).GetObservationById(id),
                "Planting" => new PlantingsRepository(db).GetObservationById(id),
                "Preservation" => new PreservationRepository(db).GetObservationById(id),
                "Inventory" => new InventoryRepository(db).GetObservationById(id),
                "Seeds" => new SeedPacketRepository(db).GetObservationById(id),
                _ => new ObservationRepository(db).GetObservationById(id),
            };
        }
    }
}
