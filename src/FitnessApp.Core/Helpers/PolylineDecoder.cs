namespace FitnessApp.Core.Helpers;

public static class PolylineDecoder
{
    /// <summary>
    /// Decodes a Google encoded polyline string into a list of (latitude, longitude) pairs.
    /// Used to decode Strava's summary_polyline and map.polyline fields.
    /// </summary>
    public static List<(double Latitude, double Longitude)> Decode(string encodedPolyline)
    {
        var points = new List<(double, double)>();
        if (string.IsNullOrEmpty(encodedPolyline))
            return points;

        int index = 0;
        int lat = 0;
        int lng = 0;

        while (index < encodedPolyline.Length)
        {
            lat += DecodeNextValue(encodedPolyline, ref index);
            lng += DecodeNextValue(encodedPolyline, ref index);
            points.Add((lat / 1e5, lng / 1e5));
        }

        return points;
    }

    private static int DecodeNextValue(string encoded, ref int index)
    {
        int result = 0;
        int shift = 0;
        int b;

        do
        {
            b = encoded[index++] - 63;
            result |= (b & 0x1F) << shift;
            shift += 5;
        } while (b >= 0x20);

        return (result & 1) != 0 ? ~(result >> 1) : (result >> 1);
    }
}
