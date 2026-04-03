// MongoDB initialization script
// Runs once when the container is first created

db = db.getSiblingDB('ottplayer');

// Create application user with least-privilege access
db.createUser({
  user: 'ottplayer_app',
  pwd: 'ottplayer_app_password',
  roles: [
    { role: 'readWrite', db: 'ottplayer' }
  ]
});

// Create collections with schema validation
db.createCollection('users', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['email', 'passwordHash', 'role', 'isActive', 'createdAt'],
      properties: {
        email: { bsonType: 'string', description: 'Must be a valid email string' },
        passwordHash: { bsonType: 'string' },
        role: { enum: ['User', 'Admin'], description: 'Must be User or Admin' },
        isActive: { bsonType: 'bool' },
        createdAt: { bsonType: 'date' }
      }
    }
  }
});

db.createCollection('playlists', {
  validator: {
    $jsonSchema: {
      bsonType: 'object',
      required: ['userId', 'name', 'source', 'createdAt'],
      properties: {
        userId: { bsonType: 'string' },
        name: { bsonType: 'string' },
        source: { enum: ['Upload', 'Url'] },
        channelCount: { bsonType: 'int' },
        isValid: { bsonType: 'bool' },
        isDeleted: { bsonType: 'bool' }
      }
    }
  }
});

db.createCollection('channels');
db.createCollection('logs');

// Seed an admin user (password: Admin@123456 — CHANGE IN PRODUCTION)
db.users.insertOne({
  _id: new ObjectId().toString(),
  email: 'admin@ottplayer.local',
  // BCrypt hash of 'Admin@123456' with work factor 12
  passwordHash: '$2a$12$sIqlllfPe.zkPNHsM48VNugSNg6UBOAwwkVT/fgFA0RuM0pbsnhhu',
  displayName: 'Administrator',
  role: 'Admin',
  isActive: true,
  createdAt: new Date(),
  refreshTokens: []
});

print('OttPlayer database initialized successfully.');
