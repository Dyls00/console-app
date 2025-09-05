using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Bson;

namespace App.Dbase
{
    public class Dbase
    {
        public readonly MongoClient _client;

        public Dbase(string MongoUri)
        {
            _client = new MongoClient(MongoUri);
        }

        public IMongoCollection<BsonDocument> Getcollection(string dbname, string collection) {
            var db = _client.GetDatabase(dbname);
            db.CreateCollection("message");
            return db.GetCollection<BsonDocument>(collection);
        }

        public void addMesssage(string dbname, string collection, string user, string userId, string message)
        {
            var coll = Getcollection(dbname, collection);
            var doc = new BsonDocument
            {
                { "username", user },
                { "userId", userId },
                { "message", message },
                { "timestamp", DateTime.UtcNow }
            };
            coll.InsertOne(doc);
        }
    }
}
