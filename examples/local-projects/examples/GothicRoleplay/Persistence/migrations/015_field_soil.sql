-- State of the soil of fields where players work, from 0 to 100. The fields themselves are in the content (missions.json).
CREATE TABLE field_soil (
    field  text              PRIMARY KEY,
    soil   double precision  NOT NULL
);
