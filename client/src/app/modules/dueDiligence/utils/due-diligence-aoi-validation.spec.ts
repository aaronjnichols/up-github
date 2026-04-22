import {
  dueDiligenceAoiMaxAcres,
  getUploadedAoiValidationResult,
} from 'app/modules/dueDiligence/utils/due-diligence-aoi-validation';
import Feature from 'ol/Feature';
import LineString from 'ol/geom/LineString';
import { fromLonLat } from 'ol/proj';

describe('dueDiligenceAoiValidation', () => {
  it('measures donut-shaped closed linework by its net acreage', () => {
    const outerBoundary = new Feature({
      geometry: new LineString([
        fromLonLat([-111.5, 33.4]),
        fromLonLat([-111.4, 33.4]),
        fromLonLat([-111.4, 33.5]),
        fromLonLat([-111.5, 33.5]),
        fromLonLat([-111.5, 33.4]),
      ]),
    });
    const innerBoundary = new Feature({
      geometry: new LineString([
        fromLonLat([-111.49, 33.41]),
        fromLonLat([-111.41, 33.41]),
        fromLonLat([-111.41, 33.49]),
        fromLonLat([-111.49, 33.49]),
        fromLonLat([-111.49, 33.41]),
      ]),
    });

    const outerBoundaryValidation = getUploadedAoiValidationResult([outerBoundary]);
    const donutValidation = getUploadedAoiValidationResult([outerBoundary, innerBoundary]);

    expect(outerBoundaryValidation?.exceedsLimit).toBe(true);
    expect(donutValidation?.exceedsLimit).toBe(false);
    expect(donutValidation?.acres).toBeLessThan(dueDiligenceAoiMaxAcres);
  });
});
